```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.72GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.65 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |------------:|-------------:|----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |    **11.84 μs** |     **0.592 μs** |  **0.352 μs** |  **1.00** |    **0.00** |  **0.1526** | **0.0610** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |    11.37 μs |     0.060 μs |  0.035 μs |  0.96 |    0.03 |  0.1984 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |   120.80 μs |     4.899 μs |  2.915 μs | 10.21 |    0.37 |  2.1973 | 1.3428 |  43.28 KB |       17.31 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |    57.74 μs |     0.255 μs |  0.169 μs |  4.88 |    0.14 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |             |              |           |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |    11.87 μs |     1.381 μs |  0.076 μs |  1.00 |    0.00 |  0.1526 | 0.0610 |    2.5 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |    11.80 μs |     0.586 μs |  0.032 μs |  0.99 |    0.01 |  0.1984 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |   133.99 μs |   462.864 μs | 25.371 μs | 11.29 |    1.85 |  1.4648 | 0.7324 |  24.22 KB |        9.69 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |    57.24 μs |     6.148 μs |  0.337 μs |  4.82 |    0.04 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |             |              |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |    **96.45 μs** |     **2.806 μs** |  **1.467 μs** |     **?** |       **?** |  **1.3428** | **0.4883** |  **22.35 KB** |           **?** |
|                                     |            |                |             |                  |             |              |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |    99.15 μs |   211.298 μs | 11.582 μs |     ? |       ? |  1.3428 | 0.3662 |  22.35 KB |           ? |
|                                     |            |                |             |                  |             |              |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               |   **455.14 μs** |    **11.987 μs** |  **6.270 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **111.11 KB** |           **?** |
|                                     |            |                |             |                  |             |              |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               |   489.24 μs |   814.819 μs | 44.663 μs |     ? |       ? |  6.3477 | 1.9531 | 111.11 KB |           ? |
|                                     |            |                |             |                  |             |              |           |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              |   **913.52 μs** |    **52.787 μs** | **27.609 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **222.06 KB** |           **?** |
|                                     |            |                |             |                  |             |              |           |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 1,021.46 μs | 1,652.010 μs | 90.552 μs |     ? |       ? | 12.6953 | 3.9063 | 222.06 KB |           ? |

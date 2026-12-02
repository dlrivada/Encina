```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.04 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean        | Error        | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |------------:|-------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |    **11.90 μs** |     **0.409 μs** |   **0.243 μs** |  **1.00** |    **0.00** |  **0.1526** | **0.0610** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |    11.67 μs |     0.080 μs |   0.053 μs |  0.98 |    0.02 |  0.1984 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |   128.43 μs |     5.494 μs |   3.270 μs | 10.79 |    0.34 |  2.1973 | 1.3428 |  43.15 KB |       17.26 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |    60.16 μs |     0.566 μs |   0.375 μs |  5.06 |    0.10 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |    11.81 μs |     4.736 μs |   0.260 μs |  1.00 |    0.00 |  0.1984 | 0.1068 |    3.6 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |    12.52 μs |     0.624 μs |   0.034 μs |  1.06 |    0.02 |  0.1984 |      - |    3.4 KB |        0.94 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |   132.75 μs |   430.556 μs |  23.600 μs | 11.24 |    1.74 |  1.4648 | 0.4883 |  24.22 KB |        6.72 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |    59.10 μs |     8.224 μs |   0.451 μs |  5.00 |    0.10 |  0.9766 |      - |  16.41 KB |        4.55 |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |    **91.81 μs** |     **2.179 μs** |   **1.140 μs** |     **?** |       **?** |  **1.3428** | **0.3662** |  **22.35 KB** |           **?** |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |    97.12 μs |   215.826 μs |  11.830 μs |     ? |       ? |  1.3428 | 0.3662 |  22.35 KB |           ? |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               |   **480.36 μs** |    **19.548 μs** |  **10.224 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **111.11 KB** |           **?** |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               |   490.06 μs |   885.142 μs |  48.518 μs |     ? |       ? |  6.3477 | 1.9531 | 111.11 KB |           ? |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              |   **891.24 μs** |    **35.488 μs** |  **18.561 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **222.06 KB** |           **?** |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 1,005.71 μs | 1,849.292 μs | 101.366 μs |     ? |       ? | 12.6953 | 3.9063 | 222.06 KB |           ? |

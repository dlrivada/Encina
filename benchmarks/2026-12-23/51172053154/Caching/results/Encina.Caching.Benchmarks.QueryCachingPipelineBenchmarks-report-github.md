```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.62GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.58 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **8.485 μs** |     **0.5678 μs** |  **0.3379 μs** |  **1.00** |    **0.00** |  **0.1373** | **0.0610** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   8.144 μs |     0.0461 μs |  0.0274 μs |  0.96 |    0.04 |  0.1984 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  88.926 μs |     5.4157 μs |  3.2228 μs | 10.49 |    0.54 |  2.1973 | 1.3428 |  43.12 KB |       17.47 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  40.016 μs |     0.2161 μs |  0.1286 μs |  4.72 |    0.18 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   8.102 μs |     2.9595 μs |  0.1622 μs |  1.00 |    0.00 |  0.1831 | 0.1068 |   3.56 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   7.996 μs |     1.1660 μs |  0.0639 μs |  0.99 |    0.02 |  0.1984 |      - |   3.37 KB |        0.94 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                | 104.690 μs |   477.4783 μs | 26.1722 μs | 12.93 |    2.81 |  1.4648 | 0.7324 |  24.22 KB |        6.80 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  39.916 μs |     6.6887 μs |  0.3666 μs |  4.93 |    0.09 |  0.9766 |      - |  16.41 KB |        4.60 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **62.366 μs** |     **2.3826 μs** |  **1.2462 μs** |     **?** |       **?** |  **1.2207** | **0.3662** |  **21.72 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  68.445 μs |   214.7895 μs | 11.7733 μs |     ? |       ? |  1.2207 | 0.3662 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **326.216 μs** |     **8.1948 μs** |  **4.2860 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **107.98 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 339.950 μs |   849.3900 μs | 46.5579 μs |     ? |       ? |  6.3477 | 1.9531 | 107.98 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **643.762 μs** |    **37.6763 μs** | **19.7054 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **215.81 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 683.892 μs | 1,487.5073 μs | 81.5353 μs |     ? |       ? | 12.6953 | 3.9063 | 215.81 KB |           ? |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 4.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.09 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev      | Median     | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|------------:|-----------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **8.133 μs** |     **0.4983 μs** |   **0.2966 μs** |   **8.173 μs** |  **1.00** |    **0.00** | **0.0305** | **0.0153** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   6.806 μs |     0.0204 μs |   0.0107 μs |   6.806 μs |  0.84 |    0.03 | 0.0381 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  75.295 μs |     4.1494 μs |   2.4692 μs |  75.997 μs |  9.27 |    0.44 | 0.3662 | 0.2441 |  43.16 KB |       17.26 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  33.827 μs |     1.6295 μs |   0.9697 μs |  33.358 μs |  4.16 |    0.19 | 0.1831 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   7.900 μs |     1.9104 μs |   0.1047 μs |   7.911 μs |  1.00 |    0.00 | 0.0305 | 0.0153 |   3.61 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   7.103 μs |     6.0445 μs |   0.3313 μs |   7.155 μs |  0.90 |    0.04 | 0.0381 |      - |    3.4 KB |        0.94 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  94.103 μs |   653.6717 μs |  35.8300 μs |  74.589 μs | 11.91 |    3.93 | 0.2441 | 0.1221 |  24.22 KB |        6.72 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  33.264 μs |     1.1908 μs |   0.0653 μs |  33.250 μs |  4.21 |    0.05 | 0.1831 |      - |  16.41 KB |        4.55 |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **61.177 μs** |     **6.6204 μs** |   **3.4626 μs** |  **61.362 μs** |     **?** |       **?** | **0.2441** | **0.1221** |  **22.34 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  69.031 μs |   255.1773 μs |  13.9871 μs |  62.746 μs |     ? |       ? | 0.2441 | 0.1831 |  22.34 KB |           ? |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **282.661 μs** |    **25.2950 μs** |  **13.2298 μs** | **280.853 μs** |     **?** |       **?** | **0.9766** | **0.4883** |  **111.1 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 325.662 μs |   928.6472 μs |  50.9023 μs | 313.109 μs |     ? |       ? | 0.9766 | 0.4883 |  111.1 KB |           ? |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **564.218 μs** |    **40.1462 μs** |  **20.9973 μs** | **557.551 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **222.04 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 658.394 μs | 2,432.1032 μs | 133.3118 μs | 629.617 μs |     ? |       ? | 1.9531 | 0.9766 | 222.04 KB |           ? |

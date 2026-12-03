```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev      | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|------------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **7.893 μs** |     **1.0923 μs** |   **0.5713 μs** |  **1.00** |    **0.00** |  **0.1526** | **0.0610** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   6.596 μs |     0.3478 μs |   0.2300 μs |  0.84 |    0.07 |  0.2060 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  83.228 μs |    19.1896 μs |  12.6927 μs | 10.60 |    1.73 |  2.1973 | 1.4648 |  43.19 KB |       17.27 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  35.513 μs |     1.5463 μs |   1.0228 μs |  4.52 |    0.35 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   7.215 μs |     5.5742 μs |   0.3055 μs |  1.00 |    0.00 |  0.1526 | 0.0610 |    2.5 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   6.617 μs |     2.4934 μs |   0.1367 μs |  0.92 |    0.04 |  0.2060 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  94.929 μs |   560.7690 μs |  30.7376 μs | 13.17 |    3.73 |  1.4648 | 0.7324 |  24.22 KB |        9.69 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  35.745 μs |    10.0036 μs |   0.5483 μs |  4.96 |    0.19 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **57.076 μs** |     **6.1351 μs** |   **3.2088 μs** |     **?** |       **?** |  **1.3428** | **0.4883** |  **22.35 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  69.429 μs |   236.5641 μs |  12.9669 μs |     ? |       ? |  1.3428 | 0.4272 |  22.35 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **287.390 μs** |    **19.7352 μs** |  **10.3219 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **111.11 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 307.879 μs |   782.8815 μs |  42.9124 μs |     ? |       ? |  6.3477 | 1.9531 | 111.11 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **581.904 μs** |    **76.3832 μs** |  **39.9499 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **222.06 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 624.679 μs | 1,987.1528 μs | 108.9226 μs |     ? |       ? | 12.6953 | 3.9063 | 222.06 KB |           ? |

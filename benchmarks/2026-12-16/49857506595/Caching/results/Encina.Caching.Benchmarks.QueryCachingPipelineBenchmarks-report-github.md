```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **6.812 μs** |     **0.8068 μs** |  **0.4801 μs** |  **1.00** |    **0.00** |  **0.1450** | **0.0687** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   5.342 μs |     0.1182 μs |  0.0703 μs |  0.79 |    0.05 |  0.2060 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  69.303 μs |     4.5786 μs |  2.7247 μs | 10.22 |    0.79 |  2.1973 | 1.5869 |  43.18 KB |       17.49 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  26.489 μs |     0.1715 μs |  0.1020 μs |  3.91 |    0.27 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   6.880 μs |     3.2144 μs |  0.1762 μs |  1.00 |    0.00 |  0.1450 | 0.0687 |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   5.349 μs |     0.7938 μs |  0.0435 μs |  0.78 |    0.02 |  0.2060 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  75.540 μs |   436.6544 μs | 23.9345 μs | 10.98 |    3.03 |  1.4648 | 0.6104 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  26.602 μs |     2.1030 μs |  0.1153 μs |  3.87 |    0.09 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **47.985 μs** |     **2.6056 μs** |  **1.3628 μs** |     **?** |       **?** |  **1.7090** | **0.8545** |  **31.26 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  54.019 μs |   218.9729 μs | 12.0026 μs |     ? |       ? |  1.2817 | 0.4272 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **262.790 μs** |    **21.3728 μs** | **11.1784 μs** |     **?** |       **?** |  **6.5918** | **2.1973** | **107.98 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 265.992 μs |   645.3426 μs | 35.3734 μs |     ? |       ? |  6.5918 | 2.1973 | 107.98 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **527.894 μs** |    **70.9362 μs** | **42.2130 μs** |     **?** |       **?** | **13.1836** | **4.3945** | **215.81 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 552.335 μs | 1,313.3107 μs | 71.9870 μs |     ? |       ? | 13.1836 | 4.3945 | 215.81 KB |           ? |

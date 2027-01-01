```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.49GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.25 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **7.515 μs** |     **0.9319 μs** |  **0.5546 μs** |  **1.00** |    **0.00** |  **0.1450** | **0.0687** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   5.456 μs |     0.1102 μs |  0.0656 μs |  0.73 |    0.05 |  0.2060 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  72.652 μs |     5.9620 μs |  3.5479 μs |  9.71 |    0.82 |  2.1973 | 1.3428 |  43.15 KB |       17.48 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  26.859 μs |     0.2572 μs |  0.1530 μs |  3.59 |    0.25 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   7.123 μs |     5.0485 μs |  0.2767 μs |  1.00 |    0.00 |  0.1450 | 0.0687 |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   5.322 μs |     1.4604 μs |  0.0800 μs |  0.75 |    0.03 |  0.2060 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  72.238 μs |   415.5499 μs | 22.7777 μs | 10.15 |    2.80 |  1.4648 | 0.7324 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  27.214 μs |     3.6309 μs |  0.1990 μs |  3.82 |    0.13 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **46.878 μs** |     **1.4618 μs** |  **0.8699 μs** |     **?** |       **?** |  **1.7090** | **0.7935** |  **31.22 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  51.809 μs |   211.3588 μs | 11.5853 μs |     ? |       ? |  1.2817 | 0.4272 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **251.091 μs** |    **39.4555 μs** | **23.4793 μs** |     **?** |       **?** |  **6.5918** | **2.1973** | **107.98 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 264.025 μs |   772.6187 μs | 42.3498 μs |     ? |       ? |  6.5918 | 2.1973 | 107.98 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **548.361 μs** |    **76.5051 μs** | **45.5270 μs** |     **?** |       **?** | **13.1836** | **4.3945** | **215.81 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 556.187 μs | 1,037.6044 μs | 56.8746 μs |     ? |       ? | 13.1836 | 4.3945 | 215.81 KB |           ? |

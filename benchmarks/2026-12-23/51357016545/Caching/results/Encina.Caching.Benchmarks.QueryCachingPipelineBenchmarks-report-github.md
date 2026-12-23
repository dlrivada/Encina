```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.09GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.53 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev     | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|-----------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **7.825 μs** |     **0.6501 μs** |  **0.3869 μs** |  **1.00** |    **0.00** | **0.0153** |      **-** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   9.274 μs |     0.0568 μs |  0.0376 μs |  1.19 |    0.06 | 0.0305 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  89.080 μs |     4.7532 μs |  2.8285 μs | 11.41 |    0.64 | 0.3662 | 0.2441 |   43.2 KB |       17.50 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  46.575 μs |     0.1978 μs |  0.1035 μs |  5.97 |    0.28 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   7.902 μs |     6.0544 μs |  0.3319 μs |  1.00 |    0.00 | 0.0153 |      - |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   9.401 μs |     0.4145 μs |  0.0227 μs |  1.19 |    0.04 | 0.0305 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                | 110.189 μs |   663.8489 μs | 36.3878 μs | 13.96 |    4.03 | 0.2441 | 0.1221 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  47.739 μs |     4.4713 μs |  0.2451 μs |  6.05 |    0.22 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **73.096 μs** |     **1.4596 μs** |  **0.7634 μs** |     **?** |       **?** | **0.2441** | **0.1221** |  **21.72 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  79.424 μs |   231.4513 μs | 12.6866 μs |     ? |       ? | 0.2441 | 0.1221 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **359.814 μs** |    **18.5549 μs** |  **9.7046 μs** |     **?** |       **?** | **0.9766** | **0.4883** | **107.97 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 373.665 μs | 1,022.8290 μs | 56.0647 μs |     ? |       ? | 0.9766 | 0.4883 | 107.97 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **700.383 μs** |    **31.0329 μs** | **16.2308 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **215.79 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 695.782 μs |   147.7538 μs |  8.0989 μs |     ? |       ? | 1.9531 | 0.9766 | 215.79 KB |           ? |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.78 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **8.396 μs** |     **0.2753 μs** |   **0.1638 μs** |  **1.00** |    **0.00** | **0.0305** | **0.0153** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   7.403 μs |     0.0134 μs |   0.0080 μs |  0.88 |    0.02 | 0.0381 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  79.191 μs |     3.0404 μs |   1.8093 μs |  9.44 |    0.27 | 0.3662 | 0.2441 |  43.23 KB |       17.29 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  39.555 μs |     0.1393 μs |   0.0922 μs |  4.71 |    0.09 | 0.1831 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   8.194 μs |     1.9697 μs |   0.1080 μs |  1.00 |    0.00 | 0.0305 | 0.0153 |    2.5 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   7.455 μs |     0.3966 μs |   0.0217 μs |  0.91 |    0.01 | 0.0381 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  99.714 μs |   619.4479 μs |  33.9540 μs | 12.17 |    3.59 | 0.2441 | 0.1221 |  24.22 KB |        9.69 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  37.530 μs |     2.5160 μs |   0.1379 μs |  4.58 |    0.05 | 0.1831 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **62.227 μs** |     **1.3549 μs** |   **0.7087 μs** |     **?** |       **?** | **0.2441** | **0.1221** |  **22.34 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  67.896 μs |   181.2861 μs |   9.9369 μs |     ? |       ? | 0.2441 | 0.1221 |  22.34 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **300.972 μs** |    **13.6816 μs** |   **7.1558 μs** |     **?** |       **?** | **0.9766** | **0.4883** |  **111.1 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 352.224 μs | 1,349.3040 μs |  73.9599 μs |     ? |       ? | 0.9766 | 0.4883 |  111.1 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **606.797 μs** |    **31.8720 μs** |  **16.6697 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **222.04 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 695.050 μs | 2,542.2865 μs | 139.3513 μs |     ? |       ? | 1.9531 | 0.9766 | 222.04 KB |           ? |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.43GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.95 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev     | Median     | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|-----------:|-----------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **6.576 μs** |     **0.2909 μs** |  **0.1731 μs** |   **6.661 μs** |  **1.00** |    **0.00** | **0.0153** |      **-** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   7.104 μs |     0.0133 μs |  0.0088 μs |   7.105 μs |  1.08 |    0.03 | 0.0381 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  78.971 μs |     4.1843 μs |  2.4900 μs |  79.089 μs | 12.02 |    0.47 | 0.3662 | 0.2441 |  43.06 KB |       17.44 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  37.084 μs |     0.0754 μs |  0.0448 μs |  37.097 μs |  5.64 |    0.14 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   6.500 μs |     5.3861 μs |  0.2952 μs |   6.545 μs |  1.00 |    0.00 | 0.0153 |      - |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   7.057 μs |     0.2015 μs |  0.0110 μs |   7.060 μs |  1.09 |    0.04 | 0.0381 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  92.383 μs |   614.5562 μs | 33.6859 μs |  73.309 μs | 14.23 |    4.53 | 0.2441 | 0.1221 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  34.969 μs |     0.4119 μs |  0.0226 μs |  34.974 μs |  5.39 |    0.21 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **60.426 μs** |     **1.1150 μs** |  **0.6635 μs** |  **60.280 μs** |     **?** |       **?** | **0.3052** | **0.2441** |  **31.13 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  65.373 μs |   169.9077 μs |  9.3132 μs |  60.895 μs |     ? |       ? | 0.2441 | 0.1221 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **278.977 μs** |    **13.3608 μs** |  **6.9880 μs** | **280.296 μs** |     **?** |       **?** | **0.9766** | **0.4883** | **107.97 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 281.159 μs |    49.6996 μs |  2.7242 μs | 279.691 μs |     ? |       ? | 0.9766 | 0.4883 | 107.97 KB |           ? |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **572.200 μs** |    **22.2606 μs** | **11.6427 μs** | **570.596 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **215.79 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 604.457 μs | 1,291.1764 μs | 70.7737 μs | 582.118 μs |     ? |       ? | 1.9531 | 0.9766 | 215.79 KB |           ? |

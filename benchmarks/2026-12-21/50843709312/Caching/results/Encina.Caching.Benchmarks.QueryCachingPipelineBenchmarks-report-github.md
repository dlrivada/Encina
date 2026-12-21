```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.31 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev     | Median     | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|-----------:|-----------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **6.509 μs** |     **0.4379 μs** |  **0.2606 μs** |   **6.594 μs** |  **1.00** |    **0.00** | **0.0153** |      **-** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   7.028 μs |     0.0140 μs |  0.0092 μs |   7.027 μs |  1.08 |    0.04 | 0.0381 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  75.266 μs |     3.8639 μs |  2.2994 μs |  76.276 μs | 11.58 |    0.56 | 0.3662 | 0.2441 |  43.32 KB |       17.55 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  35.887 μs |     0.0473 μs |  0.0247 μs |  35.885 μs |  5.52 |    0.22 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   6.304 μs |     3.3763 μs |  0.1851 μs |   6.395 μs |  1.00 |    0.00 | 0.0305 | 0.0153 |   3.57 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   7.108 μs |     0.1484 μs |  0.0081 μs |   7.109 μs |  1.13 |    0.03 | 0.0381 |      - |   3.37 KB |        0.94 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  91.209 μs |   635.0561 μs | 34.8096 μs |  71.449 μs | 14.48 |    4.80 | 0.2441 | 0.1221 |  24.22 KB |        6.79 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  35.570 μs |     0.8455 μs |  0.0463 μs |  35.555 μs |  5.65 |    0.15 | 0.1831 |      - |  16.41 KB |        4.60 |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **62.345 μs** |     **2.7544 μs** |  **1.6391 μs** |  **62.270 μs** |     **?** |       **?** | **0.3052** | **0.2441** |  **31.22 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  65.161 μs |   163.9035 μs |  8.9841 μs |  60.332 μs |     ? |       ? | 0.2441 | 0.1221 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **291.562 μs** |    **17.6140 μs** |  **9.2125 μs** | **293.087 μs** |     **?** |       **?** | **0.9766** | **0.4883** | **107.97 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 303.043 μs |   762.0752 μs | 41.7719 μs | 287.079 μs |     ? |       ? | 0.9766 | 0.4883 | 107.97 KB |           ? |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **633.609 μs** |    **32.7961 μs** | **17.1530 μs** | **632.609 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **215.79 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 611.559 μs | 1,626.9466 μs | 89.1784 μs | 578.492 μs |     ? |       ? | 1.9531 | 0.9766 | 215.79 KB |           ? |

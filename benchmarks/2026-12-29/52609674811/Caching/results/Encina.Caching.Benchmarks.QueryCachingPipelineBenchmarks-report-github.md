```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.64GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev      | Median     | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|------------:|-----------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **6.763 μs** |     **0.4010 μs** |   **0.2386 μs** |   **6.832 μs** |  **1.00** |    **0.00** | **0.0153** |      **-** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   6.555 μs |     0.0163 μs |   0.0097 μs |   6.552 μs |  0.97 |    0.03 | 0.0381 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  76.070 μs |     6.0609 μs |   3.6068 μs |  75.236 μs | 11.26 |    0.63 | 0.3662 | 0.2441 |  42.73 KB |       17.31 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  33.915 μs |     0.5192 μs |   0.3434 μs |  33.910 μs |  5.02 |    0.18 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   6.105 μs |     5.6497 μs |   0.3097 μs |   6.126 μs |  1.00 |    0.00 | 0.0153 |      - |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   6.983 μs |     7.7956 μs |   0.4273 μs |   6.777 μs |  1.15 |    0.08 | 0.0381 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  90.720 μs |   618.2506 μs |  33.8884 μs |  71.806 μs | 14.89 |    4.86 | 0.2441 | 0.1221 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  33.469 μs |     5.7642 μs |   0.3160 μs |  33.525 μs |  5.49 |    0.25 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **61.071 μs** |     **8.9824 μs** |   **5.3453 μs** |  **58.758 μs** |     **?** |       **?** | **0.2441** | **0.1221** |  **21.72 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  61.491 μs |   207.4552 μs |  11.3713 μs |  55.069 μs |     ? |       ? | 0.2441 | 0.1221 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **292.721 μs** |    **44.7461 μs** |  **26.6277 μs** | **279.497 μs** |     **?** |       **?** | **0.9766** | **0.4883** | **107.97 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 316.473 μs | 1,349.3090 μs |  73.9602 μs | 279.555 μs |     ? |       ? | 0.9766 | 0.4883 | 107.97 KB |           ? |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **549.251 μs** |    **32.2155 μs** |  **16.8494 μs** | **546.182 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **215.79 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 609.397 μs | 1,969.0212 μs | 107.9287 μs | 551.470 μs |     ? |       ? | 1.9531 | 0.9766 | 215.79 KB |           ? |

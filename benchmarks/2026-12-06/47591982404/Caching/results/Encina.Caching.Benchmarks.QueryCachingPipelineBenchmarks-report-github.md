```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.35 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | concurrencyLevel | Mean       | Error      | StdDev     | Median     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |----------------- |-----------:|-----------:|-----------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**                |   **9.957 μs** |  **0.8958 μs** |  **0.5331 μs** |  **10.108 μs** |  **1.00** |    **0.00** |  **0.1526** | **0.0610** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | 3           | ?                |   8.131 μs |  0.0243 μs |  0.0144 μs |   8.130 μs |  0.82 |    0.04 |  0.1984 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | 3           | ?                |  99.287 μs |  5.1317 μs |  3.0538 μs |  99.634 μs | 10.00 |    0.59 |  2.1973 | 1.4648 |  43.02 KB |       17.21 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | 3           | ?                |  40.600 μs |  0.1849 μs |  0.1100 μs |  40.587 μs |  4.09 |    0.21 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |             |                  |            |            |            |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | MediumRun  | 15             | 2           | 10          | ?                |  10.186 μs |  0.3457 μs |  0.4846 μs |  10.263 μs |  1.00 |    0.00 |  0.1526 | 0.0763 |    2.5 KB |        1.00 |
| Pipeline_CacheHit                   | MediumRun  | 15             | 2           | 10          | ?                |   8.301 μs |  0.0870 μs |  0.1248 μs |   8.374 μs |  0.82 |    0.04 |  0.1984 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | MediumRun  | 15             | 2           | 10          | ?                | 104.643 μs |  2.6904 μs |  3.7716 μs | 105.011 μs | 10.30 |    0.62 |  1.4648 | 0.6104 |  24.22 KB |        9.69 |
| Pipeline_SequentialSameQuery        | MediumRun  | 15             | 2           | 10          | ?                |  40.892 μs |  0.1424 μs |  0.1950 μs |  40.893 μs |  4.02 |    0.19 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |             |                  |            |            |            |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **10**               |  **67.633 μs** |  **3.4228 μs** |  **1.7902 μs** |  **67.294 μs** |     **?** |       **?** |  **1.3428** | **0.4883** |  **22.35 KB** |           **?** |
|                                     |            |                |             |             |                  |            |            |            |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | MediumRun  | 15             | 2           | 10          | 10               |  71.579 μs |  1.9982 μs |  2.8657 μs |  71.652 μs |     ? |       ? |  1.3428 | 0.3662 |  22.35 KB |           ? |
|                                     |            |                |             |             |                  |            |            |            |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **50**               | **353.058 μs** | **47.9318 μs** | **28.5235 μs** | **344.709 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **111.11 KB** |           **?** |
|                                     |            |                |             |             |                  |            |            |            |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | MediumRun  | 15             | 2           | 10          | 50               | 366.111 μs |  8.0133 μs | 11.2335 μs | 365.215 μs |     ? |       ? |  6.3477 | 1.9531 | 111.11 KB |           ? |
|                                     |            |                |             |             |                  |            |            |            |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **100**              | **690.971 μs** | **56.1162 μs** | **29.3498 μs** | **689.173 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **222.06 KB** |           **?** |
|                                     |            |                |             |             |                  |            |            |            |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | MediumRun  | 15             | 2           | 10          | 100              | 732.026 μs | 14.8617 μs | 21.3143 μs | 727.163 μs |     ? |       ? | 12.6953 | 3.9063 | 222.06 KB |           ? |

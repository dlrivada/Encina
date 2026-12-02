```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.67GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.98 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **8.565 μs** |     **0.6116 μs** |  **0.3639 μs** |  **1.00** |    **0.00** |  **0.1526** | **0.0610** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   8.396 μs |     0.0906 μs |  0.0600 μs |  0.98 |    0.04 |  0.1984 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  86.730 μs |     3.9484 μs |  2.3496 μs | 10.14 |    0.48 |  2.1973 | 1.4648 |  42.96 KB |       17.19 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  40.583 μs |     0.0763 μs |  0.0399 μs |  4.75 |    0.19 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   8.350 μs |     4.3298 μs |  0.2373 μs |  1.00 |    0.00 |  0.1984 | 0.1221 |    3.6 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   8.033 μs |     0.4187 μs |  0.0230 μs |  0.96 |    0.02 |  0.1984 |      - |    3.4 KB |        0.95 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  98.805 μs |   478.1800 μs | 26.2107 μs | 11.84 |    2.74 |  1.4648 | 0.6104 |  24.22 KB |        6.74 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  40.605 μs |     1.3313 μs |  0.0730 μs |  4.87 |    0.12 |  0.9766 |      - |  16.41 KB |        4.56 |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **66.222 μs** |     **2.9162 μs** |  **1.5252 μs** |     **?** |       **?** |  **1.3428** | **0.4883** |  **22.35 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  68.252 μs |   186.5339 μs | 10.2246 μs |     ? |       ? |  1.3428 | 0.3662 |  22.35 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **314.410 μs** |     **9.2121 μs** |  **4.8181 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **111.11 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 342.523 μs |   958.1498 μs | 52.5194 μs |     ? |       ? |  6.3477 | 1.9531 | 111.11 KB |           ? |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **629.061 μs** |    **27.6667 μs** | **14.4702 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **222.06 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 674.518 μs | 1,595.9733 μs | 87.4807 μs |     ? |       ? | 12.6953 | 3.9063 | 222.06 KB |           ? |

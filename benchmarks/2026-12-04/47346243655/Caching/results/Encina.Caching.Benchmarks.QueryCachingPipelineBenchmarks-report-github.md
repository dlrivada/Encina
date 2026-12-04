```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.99 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean        | Error        | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |------------:|-------------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |    **13.25 μs** |     **0.669 μs** |   **0.398 μs** |  **1.00** |    **0.00** |  **0.1526** | **0.0610** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |    12.18 μs |     0.054 μs |   0.032 μs |  0.92 |    0.03 |  0.1984 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |   123.57 μs |     7.786 μs |   4.072 μs |  9.33 |    0.39 |  1.4648 | 0.7324 |  24.22 KB |        9.69 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |    59.47 μs |     0.276 μs |   0.183 μs |  4.49 |    0.13 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |    12.35 μs |     4.963 μs |   0.272 μs |  1.00 |    0.00 |  0.1526 | 0.0610 |    2.5 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |    11.92 μs |     1.527 μs |   0.084 μs |  0.97 |    0.02 |  0.1984 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |   131.00 μs |   432.339 μs |  23.698 μs | 10.61 |    1.67 |  1.4648 | 0.4883 |  24.22 KB |        9.69 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |    59.83 μs |     8.218 μs |   0.450 μs |  4.84 |    0.10 |  0.9766 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |    **97.72 μs** |     **2.758 μs** |   **1.443 μs** |     **?** |       **?** |  **1.3428** | **0.4883** |  **22.35 KB** |           **?** |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |   104.79 μs |   222.812 μs |  12.213 μs |     ? |       ? |  1.3428 | 0.3662 |  22.35 KB |           ? |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               |   **480.26 μs** |    **13.598 μs** |   **7.112 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **111.11 KB** |           **?** |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               |   505.94 μs | 1,189.545 μs |  65.203 μs |     ? |       ? |  6.3477 | 1.9531 | 111.11 KB |           ? |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              |   **969.22 μs** |    **39.151 μs** |  **20.477 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **222.06 KB** |           **?** |
|                                     |            |                |             |                  |             |              |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 1,001.76 μs | 2,043.909 μs | 112.034 μs |     ? |       ? | 12.6953 | 3.9063 | 222.06 KB |           ? |

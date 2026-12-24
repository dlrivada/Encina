```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.92GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.32 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev     | Median     | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|-----------:|-----------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **6.466 μs** |     **0.4063 μs** |  **0.2418 μs** |   **6.469 μs** |  **1.00** |    **0.00** | **0.0153** |      **-** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   7.101 μs |     0.0145 μs |  0.0096 μs |   7.100 μs |  1.10 |    0.04 | 0.0381 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  75.303 μs |     2.7596 μs |  1.6422 μs |  75.602 μs | 11.66 |    0.48 | 0.3662 | 0.2441 |  43.18 KB |       17.49 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  34.926 μs |     0.1725 μs |  0.1141 μs |  34.922 μs |  5.41 |    0.19 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   6.328 μs |     4.1021 μs |  0.2248 μs |   6.443 μs |  1.00 |    0.00 | 0.0153 |      - |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   7.045 μs |     0.2684 μs |  0.0147 μs |   7.052 μs |  1.11 |    0.04 | 0.0381 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  90.943 μs |   603.3322 μs | 33.0707 μs |  72.264 μs | 14.38 |    4.55 | 0.2441 | 0.1221 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  40.653 μs |     1.9758 μs |  0.1083 μs |  40.714 μs |  6.43 |    0.20 | 0.1831 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **61.564 μs** |     **1.1279 μs** |  **0.6712 μs** |  **61.414 μs** |     **?** |       **?** | **0.3052** | **0.2441** |  **31.05 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  67.839 μs |   233.0236 μs | 12.7728 μs |  61.699 μs |     ? |       ? | 0.2441 | 0.1831 |  21.72 KB |           ? |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **290.636 μs** |    **10.5967 μs** |  **5.5423 μs** | **290.727 μs** |     **?** |       **?** | **0.9766** | **0.4883** | **107.97 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 306.005 μs |   875.6185 μs | 47.9956 μs | 285.604 μs |     ? |       ? | 0.9766 | 0.4883 | 107.97 KB |           ? |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **568.965 μs** |    **39.5147 μs** | **20.6670 μs** | **570.336 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **215.79 KB** |           **?** |
|                                     |            |                |             |                  |            |               |            |            |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 602.608 μs | 1,476.3381 μs | 80.9231 μs | 564.839 μs |     ? |       ? | 1.9531 | 0.9766 | 215.79 KB |           ? |

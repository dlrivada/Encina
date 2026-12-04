```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.72 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **8.668 μs** |     **0.4639 μs** |   **0.2761 μs** |  **1.00** |    **0.00** | **0.0305** | **0.0153** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   7.898 μs |     0.0409 μs |   0.0270 μs |  0.91 |    0.03 | 0.0305 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  80.460 μs |     2.6517 μs |   1.5780 μs |  9.29 |    0.33 | 0.3662 | 0.2441 |  42.93 KB |       17.17 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  37.031 μs |     0.1605 μs |   0.1061 μs |  4.28 |    0.13 | 0.1831 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   8.721 μs |     1.6749 μs |   0.0918 μs |  1.00 |    0.00 | 0.0305 | 0.0153 |    2.5 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   7.761 μs |     1.0982 μs |   0.0602 μs |  0.89 |    0.01 | 0.0305 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  98.153 μs |   571.2299 μs |  31.3110 μs | 11.26 |    3.11 | 0.2441 | 0.1221 |  24.22 KB |        9.69 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  36.922 μs |     1.2427 μs |   0.0681 μs |  4.23 |    0.04 | 0.1831 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **63.166 μs** |     **2.1021 μs** |   **1.0994 μs** |     **?** |       **?** | **0.2441** | **0.1221** |  **22.34 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  67.117 μs |   154.5069 μs |   8.4690 μs |     ? |       ? | 0.2441 | 0.1221 |  22.34 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **303.501 μs** |     **9.3846 μs** |   **4.9083 μs** |     **?** |       **?** | **0.9766** | **0.4883** |  **111.1 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 350.916 μs | 1,305.0133 μs |  71.5322 μs |     ? |       ? | 0.9766 | 0.4883 |  111.1 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **599.225 μs** |    **19.7875 μs** |  **10.3492 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **222.04 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 697.070 μs | 2,598.1124 μs | 142.4113 μs |     ? |       ? | 1.9531 | 0.9766 | 222.04 KB |           ? |

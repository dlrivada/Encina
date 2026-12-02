```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.02GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.01 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |  **10.381 μs** |     **0.4201 μs** |   **0.2500 μs** |  **1.00** |    **0.00** | **0.0305** | **0.0153** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   9.709 μs |     0.0576 μs |   0.0381 μs |  0.94 |    0.02 | 0.0305 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                | 100.911 μs |     3.7662 μs |   2.2412 μs |  9.73 |    0.30 | 0.3662 | 0.2441 |  43.15 KB |       17.26 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  48.119 μs |     0.3102 μs |   0.1846 μs |  4.64 |    0.11 | 0.1831 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |  10.374 μs |     1.7969 μs |   0.0985 μs |  1.00 |    0.00 | 0.0305 | 0.0153 |    2.5 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   9.881 μs |     0.6149 μs |   0.0337 μs |  0.95 |    0.01 | 0.0305 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                | 121.551 μs |   735.1922 μs |  40.2984 μs | 11.72 |    3.37 | 0.2441 | 0.1221 |  24.22 KB |        9.69 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  48.729 μs |     0.9183 μs |   0.0503 μs |  4.70 |    0.04 | 0.1831 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **77.664 μs** |     **1.8122 μs** |   **0.9478 μs** |     **?** |       **?** | **0.2441** | **0.1221** |  **22.34 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  85.912 μs |   189.4849 μs |  10.3863 μs |     ? |       ? | 0.2441 | 0.1221 |  22.34 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **378.800 μs** |    **11.0791 μs** |   **5.7946 μs** |     **?** |       **?** | **0.9766** | **0.4883** |  **111.1 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 425.462 μs | 1,486.8552 μs |  81.4996 μs |     ? |       ? | 0.9766 | 0.4883 |  111.1 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **763.955 μs** |    **38.0258 μs** |  **19.8882 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **222.04 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 863.467 μs | 2,880.1383 μs | 157.8701 μs |     ? |       ? | 1.9531 | 0.9766 | 222.04 KB |           ? |

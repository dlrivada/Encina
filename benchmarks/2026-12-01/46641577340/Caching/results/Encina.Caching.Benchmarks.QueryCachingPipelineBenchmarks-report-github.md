```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.28GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.72 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                              | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean       | Error         | StdDev      | Ratio | RatioSD | Gen0   | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |----------------- |-----------:|--------------:|------------:|------:|--------:|-------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |   **7.543 μs** |     **0.2853 μs** |   **0.1698 μs** |  **1.00** |    **0.00** | **0.0305** | **0.0153** |    **2.5 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | ?                |   7.496 μs |     0.0342 μs |   0.0226 μs |  0.99 |    0.02 | 0.0381 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | ?                |  75.513 μs |     3.5374 μs |   2.1050 μs | 10.02 |    0.34 | 0.3662 | 0.2441 |  43.15 KB |       17.26 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | ?                |  39.072 μs |     0.0801 μs |   0.0530 μs |  5.18 |    0.11 | 0.1831 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_CacheMiss                  | ShortRun   | 3              | 1           | ?                |   7.953 μs |     1.4741 μs |   0.0808 μs |  1.00 |    0.00 | 0.0305 | 0.0153 |    2.5 KB |        1.00 |
| Pipeline_CacheHit                   | ShortRun   | 3              | 1           | ?                |   7.872 μs |     0.2586 μs |   0.0142 μs |  0.99 |    0.01 | 0.0305 |      - |    3.4 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | ShortRun   | 3              | 1           | ?                |  93.323 μs |   630.3152 μs |  34.5497 μs | 11.74 |    3.76 | 0.2441 | 0.1221 |  24.22 KB |        9.69 |
| Pipeline_SequentialSameQuery        | ShortRun   | 3              | 1           | ?                |  36.835 μs |     1.4125 μs |   0.0774 μs |  4.63 |    0.04 | 0.1831 |      - |  16.41 KB |        6.56 |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **60.389 μs** |     **1.9723 μs** |   **1.0316 μs** |     **?** |       **?** | **0.2441** | **0.1221** |  **22.34 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 10               |  68.724 μs |   266.8913 μs |  14.6292 μs |     ? |       ? | 0.2441 | 0.1831 |  22.34 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **290.675 μs** |    **13.4278 μs** |   **7.0230 μs** |     **?** |       **?** | **0.9766** | **0.4883** |  **111.1 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 50               | 317.549 μs | 1,077.2003 μs |  59.0450 μs |     ? |       ? | 0.9766 | 0.4883 |  111.1 KB |           ? |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **577.706 μs** |    **22.5917 μs** |  **11.8159 μs** |     **?** |       **?** | **1.9531** | **0.9766** | **222.04 KB** |           **?** |
|                                     |            |                |             |                  |            |               |             |       |         |        |        |           |             |
| Pipeline_ConcurrentAccess           | ShortRun   | 3              | 1           | 100              | 692.330 μs | 2,523.1785 μs | 138.3039 μs |     ? |       ? | 1.9531 | 0.9766 | 222.04 KB |           ? |

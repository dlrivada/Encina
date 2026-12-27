```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.51 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | concurrencyLevel | Mean       | Error      | StdDev     | Ratio | RatioSD | Gen0    | Gen1   | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |----------------- |-----------:|-----------:|-----------:|------:|--------:|--------:|-------:|----------:|------------:|
| **Pipeline_CacheMiss**                  | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**                |   **6.774 μs** |  **0.3365 μs** |  **0.2002 μs** |  **1.00** |    **0.00** |  **0.1373** | **0.0610** |   **2.47 KB** |        **1.00** |
| Pipeline_CacheHit                   | Job-YFEFPZ | 10             | Default     | 3           | ?                |   5.775 μs |  0.2431 μs |  0.1608 μs |  0.85 |    0.03 |  0.2060 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | Job-YFEFPZ | 10             | Default     | 3           | ?                |  69.086 μs |  6.9027 μs |  4.1077 μs | 10.21 |    0.64 |  2.1973 | 1.4648 |  43.22 KB |       17.51 |
| Pipeline_SequentialSameQuery        | Job-YFEFPZ | 10             | Default     | 3           | ?                |  28.793 μs |  0.5076 μs |  0.3021 μs |  4.25 |    0.13 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| Pipeline_CacheMiss                  | MediumRun  | 15             | 2           | 10          | ?                |   7.710 μs |  0.2782 μs |  0.3900 μs |  1.00 |    0.00 |  0.1450 | 0.0687 |   2.47 KB |        1.00 |
| Pipeline_CacheHit                   | MediumRun  | 15             | 2           | 10          | ?                |   5.657 μs |  0.0342 μs |  0.0512 μs |  0.74 |    0.04 |  0.2060 |      - |   3.37 KB |        1.36 |
| Pipeline_SequentialDifferentQueries | MediumRun  | 15             | 2           | 10          | ?                |  77.396 μs |  3.4333 μs |  4.9240 μs | 10.06 |    0.80 |  1.4648 | 0.6104 |  24.22 KB |        9.81 |
| Pipeline_SequentialSameQuery        | MediumRun  | 15             | 2           | 10          | ?                |  28.906 μs |  0.2875 μs |  0.4303 μs |  3.76 |    0.19 |  0.9766 |      - |  16.41 KB |        6.65 |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **10**               |  **52.141 μs** |  **4.0244 μs** |  **2.3948 μs** |     **?** |       **?** |  **1.7090** | **0.7935** |  **31.15 KB** |           **?** |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | MediumRun  | 15             | 2           | 10          | 10               |  56.030 μs |  1.3937 μs |  1.9988 μs |     ? |       ? |  1.2817 | 0.4272 |  21.72 KB |           ? |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **50**               | **262.011 μs** | **39.1852 μs** | **23.3185 μs** |     **?** |       **?** |  **6.3477** | **1.9531** | **107.98 KB** |           **?** |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | MediumRun  | 15             | 2           | 10          | 50               | 282.736 μs | 13.3826 μs | 17.8654 μs |     ? |       ? |  6.3477 | 1.9531 | 107.98 KB |           ? |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| **Pipeline_ConcurrentAccess**           | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **100**              | **529.171 μs** | **45.7481 μs** | **23.9271 μs** |     **?** |       **?** | **12.6953** | **3.9063** | **215.81 KB** |           **?** |
|                                     |            |                |             |             |                  |            |            |            |       |         |         |        |           |             |
| Pipeline_ConcurrentAccess           | MediumRun  | 15             | 2           | 10          | 100              | 570.047 μs | 26.3225 μs | 36.0306 μs |     ? |       ? | 13.1836 | 3.9063 | 215.81 KB |           ? |

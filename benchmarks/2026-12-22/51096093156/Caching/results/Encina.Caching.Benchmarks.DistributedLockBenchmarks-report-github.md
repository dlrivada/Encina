```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.53 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error           | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **531.5 ns** |         **6.01 ns** |       **3.98 ns** |  **1.00** |    **0.00** | **0.0229** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         553.4 ns |        14.26 ns |       9.43 ns |  1.04 |    0.02 | 0.0229 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         160.5 ns |         0.74 ns |       0.49 ns |  0.30 |    0.00 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         613.1 ns |         4.82 ns |       3.19 ns |  1.15 |    0.01 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         648.4 ns |         3.82 ns |       2.27 ns |  1.22 |    0.01 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         531.5 ns |       100.52 ns |       5.51 ns |  1.00 |    0.00 | 0.0229 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         556.3 ns |        25.26 ns |       1.38 ns |  1.05 |    0.01 | 0.0229 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         152.2 ns |         9.11 ns |       0.50 ns |  0.29 |    0.00 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         611.1 ns |       182.62 ns |      10.01 ns |  1.15 |    0.02 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         664.5 ns |        87.24 ns |       4.78 ns |  1.25 |    0.01 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **50,627,617.1 ns** |   **812,946.86 ns** | **537,714.01 ns** |     **?** |       **?** |      **-** |   **17842 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  49,670,969.5 ns | 7,913,701.46 ns | 433,776.68 ns |     ? |       ? |      - |   17842 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,844,748.2 ns** |   **212,956.03 ns** | **140,857.23 ns** |     **?** |       **?** |      **-** |  **186176 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 101,747,196.8 ns | 6,439,451.62 ns | 352,968.07 ns |     ? |       ? |      - |  187850 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,454,917.1 ns** |   **501,360.76 ns** | **331,619.10 ns** |     **?** |       **?** |      **-** |  **413843 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,655,778.1 ns | 7,266,504.40 ns | 398,301.63 ns |     ? |       ? |      - |  417330 B |           ? |

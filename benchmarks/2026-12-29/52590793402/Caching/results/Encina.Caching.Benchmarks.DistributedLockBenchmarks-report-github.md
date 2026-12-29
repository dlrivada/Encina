```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.58GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error           | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **411.4 ns** |         **3.98 ns** |       **2.37 ns** |  **1.00** |    **0.00** | **0.0234** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         410.9 ns |         2.40 ns |       1.58 ns |  1.00 |    0.01 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         121.5 ns |         0.65 ns |       0.39 ns |  0.30 |    0.00 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         434.8 ns |         2.08 ns |       1.24 ns |  1.06 |    0.01 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         533.6 ns |         3.10 ns |       1.84 ns |  1.30 |    0.01 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         382.3 ns |        42.01 ns |       2.30 ns |  1.00 |    0.00 | 0.0234 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         405.6 ns |        49.04 ns |       2.69 ns |  1.06 |    0.01 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         128.1 ns |         4.38 ns |       0.24 ns |  0.34 |    0.00 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         434.1 ns |        33.65 ns |       1.84 ns |  1.14 |    0.01 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         480.7 ns |        45.74 ns |       2.51 ns |  1.26 |    0.01 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **52,596,199.2 ns** |   **651,663.95 ns** | **387,794.76 ns** |     **?** |       **?** |      **-** |   **17512 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  50,881,865.1 ns | 7,904,099.55 ns | 433,250.37 ns |     ? |       ? |      - |   17842 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,475,283.2 ns** |   **386,229.81 ns** | **255,467.10 ns** |     **?** |       **?** |      **-** |  **187757 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 101,454,430.9 ns | 5,204,313.14 ns | 285,265.97 ns |     ? |       ? |      - |  191766 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,355,430.9 ns** |   **369,291.08 ns** | **244,263.19 ns** |     **?** |       **?** |      **-** |  **430234 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,327,018.5 ns | 4,657,941.74 ns | 255,317.51 ns |     ? |       ? |      - |  425411 B |           ? |

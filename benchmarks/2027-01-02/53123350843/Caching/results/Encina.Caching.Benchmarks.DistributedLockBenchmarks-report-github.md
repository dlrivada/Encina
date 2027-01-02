```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.94GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error            | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|-----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **500.1 ns** |          **1.25 ns** |       **0.82 ns** |  **1.00** |    **0.00** | **0.0038** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         535.2 ns |          2.31 ns |       1.53 ns |  1.07 |    0.00 | 0.0038 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         135.3 ns |          0.70 ns |       0.46 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         585.2 ns |          2.65 ns |       1.75 ns |  1.17 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         628.4 ns |          5.37 ns |       3.20 ns |  1.26 |    0.01 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         498.9 ns |         34.72 ns |       1.90 ns |  1.00 |    0.00 | 0.0038 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         543.8 ns |         38.28 ns |       2.10 ns |  1.09 |    0.01 | 0.0038 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         135.4 ns |          2.31 ns |       0.13 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         563.8 ns |         15.45 ns |       0.85 ns |  1.13 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         637.9 ns |         57.97 ns |       3.18 ns |  1.28 |    0.01 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **49,717,775.2 ns** |    **922,381.73 ns** | **610,098.40 ns** |     **?** |       **?** |      **-** |   **17837 B** |           **?** |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  50,142,318.3 ns | 12,988,061.14 ns | 711,919.46 ns |     ? |       ? |      - |   17842 B |           ? |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,678,298.2 ns** |    **404,235.93 ns** | **267,377.04 ns** |     **?** |       **?** |      **-** |  **188277 B** |           **?** |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 101,827,657.5 ns |  4,350,374.54 ns | 238,458.71 ns |     ? |       ? |      - |  185757 B |           ? |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **102,116,256.6 ns** |    **535,811.04 ns** | **354,405.83 ns** |     **?** |       **?** |      **-** |  **400157 B** |           **?** |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,735,341.9 ns |  1,550,806.53 ns |  85,004.94 ns |     ? |       ? |      - |  393525 B |           ? |

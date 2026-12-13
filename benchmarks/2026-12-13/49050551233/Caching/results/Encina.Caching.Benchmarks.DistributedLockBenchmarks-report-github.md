```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.33GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.76 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | concurrencyLevel | Mean             | Error           | StdDev          | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |----------------- |-----------------:|----------------:|----------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**                |         **333.3 ns** |         **7.95 ns** |         **4.73 ns** |  **1.00** |    **0.00** | **0.0234** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | 3           | ?                |         346.5 ns |         7.05 ns |         4.20 ns |  1.04 |    0.02 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | 3           | ?                |         107.7 ns |         1.69 ns |         1.01 ns |  0.32 |    0.01 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | 3           | ?                |         360.8 ns |         3.62 ns |         2.39 ns |  1.08 |    0.02 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | 3           | ?                |         397.3 ns |         3.12 ns |         2.06 ns |  1.19 |    0.02 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| AcquireAndReleaseLock    | MediumRun  | 15             | 2           | 10          | ?                |         330.7 ns |         5.92 ns |         8.67 ns |  1.00 |    0.00 | 0.0234 |     392 B |        1.00 |
| TryAcquireAsync_Success  | MediumRun  | 15             | 2           | 10          | ?                |         353.7 ns |         4.13 ns |         6.19 ns |  1.07 |    0.03 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | MediumRun  | 15             | 2           | 10          | ?                |         111.7 ns |         1.75 ns |         2.63 ns |  0.34 |    0.01 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | MediumRun  | 15             | 2           | 10          | ?                |         369.8 ns |         4.51 ns |         6.47 ns |  1.12 |    0.03 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | MediumRun  | 15             | 2           | 10          | ?                |         408.6 ns |         4.18 ns |         6.13 ns |  1.24 |    0.04 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **10**               |  **47,375,113.1 ns** |   **440,575.46 ns** |   **291,413.39 ns** |     **?** |       **?** |      **-** |   **17837 B** |           **?** |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 10               |  52,168,139.2 ns | 1,671,236.62 ns | 2,449,677.18 ns |     ? |       ? |      - |   17722 B |           ? |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **50**               | **102,023,618.6 ns** |   **605,176.20 ns** |   **400,286.59 ns** |     **?** |       **?** |      **-** |  **185440 B** |           **?** |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 50               | 101,517,518.4 ns |   200,553.22 ns |   293,968.34 ns |     ? |       ? |      - |  185739 B |           ? |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **100**              | **101,060,702.0 ns** |   **574,757.10 ns** |   **380,166.24 ns** |     **?** |       **?** |      **-** |  **420502 B** |           **?** |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 100              | 101,069,985.2 ns |   138,354.51 ns |   207,082.54 ns |     ? |       ? |      - |  436154 B |           ? |

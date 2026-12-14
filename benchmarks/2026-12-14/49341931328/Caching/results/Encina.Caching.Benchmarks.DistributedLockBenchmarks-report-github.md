```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.31GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error           | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **381.6 ns** |        **17.01 ns** |      **11.25 ns** |  **1.00** |    **0.00** | **0.0234** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         396.1 ns |         2.81 ns |       1.67 ns |  1.04 |    0.03 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         115.0 ns |         1.42 ns |       0.94 ns |  0.30 |    0.01 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         405.0 ns |         3.02 ns |       1.80 ns |  1.06 |    0.03 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         459.4 ns |        24.01 ns |      15.88 ns |  1.20 |    0.05 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         372.1 ns |        92.17 ns |       5.05 ns |  1.00 |    0.00 | 0.0234 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         387.7 ns |        29.52 ns |       1.62 ns |  1.04 |    0.01 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         119.5 ns |        78.45 ns |       4.30 ns |  0.32 |    0.01 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         413.6 ns |       141.69 ns |       7.77 ns |  1.11 |    0.02 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         442.5 ns |        45.25 ns |       2.48 ns |  1.19 |    0.02 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **47,736,576.4 ns** |   **341,977.98 ns** | **226,197.26 ns** |     **?** |       **?** |      **-** |   **17837 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  47,075,436.6 ns | 2,188,074.94 ns | 119,935.77 ns |     ? |       ? |      - |   17837 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,699,054.7 ns** |   **376,881.87 ns** | **249,284.02 ns** |     **?** |       **?** |      **-** |  **180427 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 102,101,381.3 ns | 2,321,330.41 ns | 127,239.95 ns |     ? |       ? |      - |  185680 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,301,491.7 ns** |   **375,211.41 ns** | **223,282.29 ns** |     **?** |       **?** |      **-** |  **414357 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,512,313.3 ns | 6,964,655.74 ns | 381,756.28 ns |     ? |       ? |      - |  414982 B |           ? |

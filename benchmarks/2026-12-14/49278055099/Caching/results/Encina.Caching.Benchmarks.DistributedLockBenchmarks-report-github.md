```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.27GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.71 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error            | StdDev          | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|-----------------:|----------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **349.3 ns** |          **4.79 ns** |         **2.50 ns** |  **1.00** |    **0.00** | **0.0234** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         353.2 ns |          3.77 ns |         2.49 ns |  1.01 |    0.01 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         109.4 ns |          1.65 ns |         0.98 ns |  0.31 |    0.00 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         378.3 ns |          4.24 ns |         2.80 ns |  1.08 |    0.01 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         413.5 ns |          4.15 ns |         2.17 ns |  1.18 |    0.01 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         349.0 ns |         49.31 ns |         2.70 ns |  1.00 |    0.00 | 0.0234 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         391.1 ns |         72.69 ns |         3.98 ns |  1.12 |    0.01 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         114.1 ns |         14.30 ns |         0.78 ns |  0.33 |    0.00 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         395.5 ns |         32.16 ns |         1.76 ns |  1.13 |    0.01 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         433.8 ns |        279.71 ns |        15.33 ns |  1.24 |    0.04 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **47,360,319.6 ns** |  **1,109,670.60 ns** |   **733,978.39 ns** |     **?** |       **?** |      **-** |   **17837 B** |           **?** |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  47,652,642.1 ns | 24,025,343.75 ns | 1,316,910.17 ns |     ? |       ? |      - |   17837 B |           ? |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,770,936.1 ns** |    **373,196.97 ns** |   **246,846.69 ns** |     **?** |       **?** |      **-** |  **184094 B** |           **?** |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 102,384,066.1 ns |     26,978.79 ns |     1,478.80 ns |     ? |       ? |      - |  185453 B |           ? |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,357,965.8 ns** |    **704,778.78 ns** |   **466,167.53 ns** |     **?** |       **?** |      **-** |  **409146 B** |           **?** |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,371,076.9 ns |    786,628.19 ns |    43,117.75 ns |     ? |       ? |      - |  417541 B |           ? |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.28 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | concurrencyLevel | Mean             | Error           | StdDev          | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |----------------- |-----------------:|----------------:|----------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**                |         **385.9 ns** |         **2.45 ns** |         **1.46 ns** |  **1.00** |    **0.00** | **0.0234** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | 3           | ?                |         407.6 ns |         3.45 ns |         2.05 ns |  1.06 |    0.01 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | 3           | ?                |         123.1 ns |         0.42 ns |         0.28 ns |  0.32 |    0.00 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | 3           | ?                |         440.0 ns |         1.99 ns |         1.32 ns |  1.14 |    0.01 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | 3           | ?                |         504.6 ns |         2.57 ns |         1.70 ns |  1.31 |    0.01 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| AcquireAndReleaseLock    | MediumRun  | 15             | 2           | 10          | ?                |         394.6 ns |         4.17 ns |         5.85 ns |  1.00 |    0.00 | 0.0234 |     392 B |        1.00 |
| TryAcquireAsync_Success  | MediumRun  | 15             | 2           | 10          | ?                |         408.7 ns |         3.81 ns |         5.22 ns |  1.04 |    0.02 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | MediumRun  | 15             | 2           | 10          | ?                |         123.6 ns |         1.12 ns |         1.65 ns |  0.31 |    0.01 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | MediumRun  | 15             | 2           | 10          | ?                |         448.7 ns |         3.09 ns |         4.53 ns |  1.14 |    0.02 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | MediumRun  | 15             | 2           | 10          | ?                |         488.1 ns |         0.61 ns |         0.88 ns |  1.24 |    0.02 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **10**               |  **50,052,367.6 ns** | **6,025,700.91 ns** | **3,985,628.06 ns** |     **?** |       **?** |      **-** |   **17202 B** |           **?** |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 10               |  47,605,288.9 ns |   505,475.64 ns |   756,572.21 ns |     ? |       ? |      - |   17837 B |           ? |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **50**               | **101,332,855.4 ns** |   **366,656.89 ns** |   **242,520.83 ns** |     **?** |       **?** |      **-** |  **188091 B** |           **?** |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 50               | 101,427,490.3 ns |   187,461.74 ns |   280,583.93 ns |     ? |       ? |      - |  186546 B |           ? |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **100**              | **101,519,619.8 ns** |   **367,644.38 ns** |   **243,174.00 ns** |     **?** |       **?** |      **-** |  **402600 B** |           **?** |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 100              | 101,777,126.4 ns |   176,807.29 ns |   264,636.85 ns |     ? |       ? |      - |  388840 B |           ? |

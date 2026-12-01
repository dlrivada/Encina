```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 3.41GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.03 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error           | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **536.7 ns** |         **4.72 ns** |       **2.47 ns** |  **1.00** |    **0.00** | **0.0153** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         574.1 ns |         4.55 ns |       3.01 ns |  1.07 |    0.01 | 0.0153 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         144.5 ns |         0.52 ns |       0.31 ns |  0.27 |    0.00 | 0.0041 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         626.2 ns |         5.34 ns |       3.53 ns |  1.17 |    0.01 | 0.0153 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         713.9 ns |         5.69 ns |       3.76 ns |  1.33 |    0.01 | 0.0172 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         563.1 ns |        63.97 ns |       3.51 ns |  1.00 |    0.00 | 0.0153 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         554.1 ns |        19.20 ns |       1.05 ns |  0.98 |    0.01 | 0.0153 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         141.0 ns |        42.06 ns |       2.31 ns |  0.25 |    0.00 | 0.0041 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         646.3 ns |        58.33 ns |       3.20 ns |  1.15 |    0.01 | 0.0153 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         696.9 ns |        34.96 ns |       1.92 ns |  1.24 |    0.01 | 0.0172 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **49,194,861.5 ns** |   **672,235.37 ns** | **444,642.08 ns** |     **?** |       **?** |      **-** |   **17703 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  49,128,831.6 ns | 2,485,060.31 ns | 136,214.54 ns |     ? |       ? |      - |   17837 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,334,615.6 ns** |   **504,723.69 ns** | **333,843.47 ns** |     **?** |       **?** |      **-** |  **192997 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 101,306,562.8 ns | 8,241,624.50 ns | 451,751.25 ns |     ? |       ? |      - |  190394 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,725,154.0 ns** |   **532,999.48 ns** | **352,546.15 ns** |     **?** |       **?** |      **-** |  **411179 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,239,876.7 ns | 3,518,269.52 ns | 192,848.23 ns |     ? |       ? |      - |  422730 B |           ? |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 0.80GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.54 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error           | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **537.6 ns** |         **2.93 ns** |       **1.94 ns** |  **1.00** |    **0.00** | **0.0153** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         549.2 ns |         2.91 ns |       1.93 ns |  1.02 |    0.00 | 0.0153 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         139.3 ns |         0.73 ns |       0.49 ns |  0.26 |    0.00 | 0.0041 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         592.4 ns |         1.29 ns |       0.67 ns |  1.10 |    0.00 | 0.0153 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         666.1 ns |         3.42 ns |       2.26 ns |  1.24 |    0.01 | 0.0172 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         546.9 ns |         6.08 ns |       0.33 ns |  1.00 |    0.00 | 0.0153 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         551.7 ns |        41.61 ns |       2.28 ns |  1.01 |    0.00 | 0.0153 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         141.1 ns |        16.66 ns |       0.91 ns |  0.26 |    0.00 | 0.0041 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         600.9 ns |        51.11 ns |       2.80 ns |  1.10 |    0.00 | 0.0153 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         675.5 ns |        11.24 ns |       0.62 ns |  1.24 |    0.00 | 0.0172 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **48,244,476.0 ns** |   **461,536.14 ns** | **305,277.58 ns** |     **?** |       **?** |      **-** |   **17837 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  48,295,631.1 ns |   635,596.26 ns |  34,839.18 ns |     ? |       ? |      - |   17665 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,387,722.9 ns** |   **262,734.64 ns** | **137,415.30 ns** |     **?** |       **?** |      **-** |  **195496 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 101,427,616.1 ns | 8,681,496.82 ns | 475,862.14 ns |     ? |       ? |      - |  192222 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,549,604.3 ns** |   **439,453.09 ns** | **290,671.01 ns** |     **?** |       **?** |      **-** |  **429461 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,788,186.0 ns | 4,018,549.00 ns | 220,270.23 ns |     ? |       ? |      - |  425072 B |           ? |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error           | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **497.9 ns** |         **1.69 ns** |       **1.12 ns** |  **1.00** |    **0.00** | **0.0038** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         519.2 ns |         4.87 ns |       3.22 ns |  1.04 |    0.01 | 0.0038 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         133.2 ns |         0.41 ns |       0.27 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         551.7 ns |         1.21 ns |       0.80 ns |  1.11 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         614.8 ns |         2.46 ns |       1.47 ns |  1.23 |    0.00 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         491.0 ns |         5.49 ns |       0.30 ns |  1.00 |    0.00 | 0.0038 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         523.5 ns |         8.70 ns |       0.48 ns |  1.07 |    0.00 | 0.0038 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         132.1 ns |         6.20 ns |       0.34 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         554.0 ns |        15.93 ns |       0.87 ns |  1.13 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         621.5 ns |        37.89 ns |       2.08 ns |  1.27 |    0.00 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **46,498,856.6 ns** | **1,121,620.69 ns** | **741,882.64 ns** |     **?** |       **?** |      **-** |   **17702 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  47,155,182.1 ns | 4,037,985.01 ns | 221,335.58 ns |     ? |       ? |      - |   17710 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,531,282.5 ns** |   **328,884.37 ns** | **217,536.65 ns** |     **?** |       **?** |      **-** |  **193938 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 101,634,137.7 ns | 9,076,952.65 ns | 497,538.41 ns |     ? |       ? |      - |  196592 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,226,663.6 ns** |   **390,707.71 ns** | **258,428.96 ns** |     **?** |       **?** |      **-** |  **432168 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,429,965.3 ns | 2,028,216.73 ns | 111,173.40 ns |     ? |       ? |      - |  412117 B |           ? |

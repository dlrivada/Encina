```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.27 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error           | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **383.0 ns** |         **1.83 ns** |       **1.21 ns** |  **1.00** |    **0.00** | **0.0043** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         406.6 ns |         1.31 ns |       0.87 ns |  1.06 |    0.00 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         105.4 ns |         0.14 ns |       0.09 ns |  0.28 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         434.0 ns |         0.68 ns |       0.45 ns |  1.13 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         490.5 ns |         1.35 ns |       0.89 ns |  1.28 |    0.00 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         385.4 ns |        14.87 ns |       0.82 ns |  1.00 |    0.00 | 0.0043 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         421.5 ns |        19.81 ns |       1.09 ns |  1.09 |    0.00 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         104.4 ns |        15.93 ns |       0.87 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         436.2 ns |        10.05 ns |       0.55 ns |  1.13 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         487.1 ns |        12.11 ns |       0.66 ns |  1.26 |    0.00 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **48,047,121.4 ns** |   **514,839.86 ns** | **340,534.69 ns** |     **?** |       **?** |      **-** |   **17837 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  47,367,948.7 ns | 9,694,857.25 ns | 531,407.84 ns |     ? |       ? |      - |   17837 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,245,097.7 ns** |   **240,025.23 ns** | **158,761.83 ns** |     **?** |       **?** |      **-** |  **193147 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 102,263,275.5 ns | 5,682,594.43 ns | 311,482.18 ns |     ? |       ? |      - |  177603 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,825,963.8 ns** |   **441,160.82 ns** | **262,527.73 ns** |     **?** |       **?** |      **-** |  **392442 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,820,577.1 ns | 2,255,902.09 ns | 123,653.61 ns |     ? |       ? |      - |  386763 B |           ? |

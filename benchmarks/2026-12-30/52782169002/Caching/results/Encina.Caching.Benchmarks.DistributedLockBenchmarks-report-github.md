```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.34GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error           | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **379.3 ns** |        **29.05 ns** |      **19.21 ns** |  **1.00** |    **0.00** | **0.0043** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         388.9 ns |         4.87 ns |       2.55 ns |  1.03 |    0.05 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         104.7 ns |         7.18 ns |       4.75 ns |  0.28 |    0.02 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         418.5 ns |         2.10 ns |       1.10 ns |  1.11 |    0.05 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         463.0 ns |         5.72 ns |       3.41 ns |  1.22 |    0.06 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         403.0 ns |       214.60 ns |      11.76 ns |  1.00 |    0.00 | 0.0043 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         400.8 ns |       272.95 ns |      14.96 ns |  1.00 |    0.04 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         101.5 ns |        31.12 ns |       1.71 ns |  0.25 |    0.01 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         430.8 ns |       458.72 ns |      25.14 ns |  1.07 |    0.06 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         462.5 ns |         6.66 ns |       0.37 ns |  1.15 |    0.03 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **53,096,232.4 ns** |   **923,851.47 ns** | **611,070.55 ns** |     **?** |       **?** |      **-** |   **17842 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  52,738,623.6 ns | 4,764,940.18 ns | 261,182.45 ns |     ? |       ? |      - |   17842 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,676,192.4 ns** |   **258,848.62 ns** | **171,212.34 ns** |     **?** |       **?** |      **-** |  **182934 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 101,758,007.1 ns | 9,376,523.00 ns | 513,958.87 ns |     ? |       ? |      - |  181467 B |           ? |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,900,862.8 ns** |   **420,063.19 ns** | **277,845.79 ns** |     **?** |       **?** |      **-** |  **404862 B** |           **?** |
|                          |            |                |             |                  |                  |                 |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,645,938.0 ns | 4,173,256.76 ns | 228,750.29 ns |     ? |       ? |      - |  400238 B |           ? |

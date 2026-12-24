```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.57 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error            | StdDev          | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|-----------------:|----------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **389.1 ns** |          **4.57 ns** |         **3.03 ns** |  **1.00** |    **0.00** | **0.0234** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         411.1 ns |          3.77 ns |         1.97 ns |  1.06 |    0.01 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         122.1 ns |          0.45 ns |         0.27 ns |  0.31 |    0.00 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         436.1 ns |          3.51 ns |         1.84 ns |  1.12 |    0.01 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         492.6 ns |          2.45 ns |         1.28 ns |  1.27 |    0.01 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         385.4 ns |         81.85 ns |         4.49 ns |  1.00 |    0.00 | 0.0234 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         408.6 ns |         13.48 ns |         0.74 ns |  1.06 |    0.01 | 0.0234 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         124.4 ns |         42.55 ns |         2.33 ns |  0.32 |    0.01 | 0.0062 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         440.4 ns |         31.20 ns |         1.71 ns |  1.14 |    0.01 | 0.0238 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         495.4 ns |         35.36 ns |         1.94 ns |  1.29 |    0.01 | 0.0257 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **52,755,397.8 ns** |    **838,574.16 ns** |   **554,664.89 ns** |     **?** |       **?** |      **-** |   **17842 B** |           **?** |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  51,242,485.9 ns | 19,351,329.30 ns | 1,060,711.66 ns |     ? |       ? |      - |   17762 B |           ? |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,731,973.4 ns** |    **411,902.34 ns** |   **272,447.89 ns** |     **?** |       **?** |      **-** |  **185430 B** |           **?** |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 101,662,022.7 ns |  5,923,894.88 ns |   324,708.67 ns |     ? |       ? |      - |  187778 B |           ? |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,238,359.4 ns** |    **285,760.07 ns** |   **189,012.59 ns** |     **?** |       **?** |      **-** |  **417490 B** |           **?** |
|                          |            |                |             |                  |                  |                  |                 |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,410,312.6 ns |  5,246,686.33 ns |   287,588.58 ns |     ? |       ? |      - |  425397 B |           ? |

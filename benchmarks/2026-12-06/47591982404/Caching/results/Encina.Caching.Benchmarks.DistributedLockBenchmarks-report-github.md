```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.75 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | concurrencyLevel | Mean             | Error           | StdDev          | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |----------------- |-----------------:|----------------:|----------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**                |         **379.4 ns** |         **1.54 ns** |         **1.02 ns** |  **1.00** |    **0.00** | **0.0043** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | 3           | ?                |         409.7 ns |         3.76 ns |         2.49 ns |  1.08 |    0.01 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | 3           | ?                |         105.3 ns |         0.16 ns |         0.09 ns |  0.28 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | 3           | ?                |         432.9 ns |         1.33 ns |         0.88 ns |  1.14 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | 3           | ?                |         484.7 ns |         2.15 ns |         1.42 ns |  1.28 |    0.00 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| AcquireAndReleaseLock    | MediumRun  | 15             | 2           | 10          | ?                |         381.0 ns |         1.41 ns |         2.06 ns |  1.00 |    0.00 | 0.0043 |     392 B |        1.00 |
| TryAcquireAsync_Success  | MediumRun  | 15             | 2           | 10          | ?                |         406.2 ns |         1.32 ns |         1.94 ns |  1.07 |    0.01 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | MediumRun  | 15             | 2           | 10          | ?                |         104.4 ns |         0.42 ns |         0.62 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | MediumRun  | 15             | 2           | 10          | ?                |         430.2 ns |         0.69 ns |         0.98 ns |  1.13 |    0.01 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | MediumRun  | 15             | 2           | 10          | ?                |         482.7 ns |         0.78 ns |         1.16 ns |  1.27 |    0.01 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **10**               |  **48,415,203.0 ns** |   **356,032.98 ns** |   **211,869.52 ns** |     **?** |       **?** |      **-** |   **17837 B** |           **?** |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 10               |  51,153,944.5 ns | 2,239,086.71 ns | 3,351,359.84 ns |     ? |       ? |      - |   17823 B |           ? |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **50**               | **101,567,534.5 ns** |   **489,778.01 ns** |   **323,957.83 ns** |     **?** |       **?** |      **-** |  **179054 B** |           **?** |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 50               | 101,629,830.0 ns |   220,537.28 ns |   330,089.84 ns |     ? |       ? |      - |  189173 B |           ? |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **100**              | **101,310,818.2 ns** |   **183,578.37 ns** |   **121,425.73 ns** |     **?** |       **?** |      **-** |  **409278 B** |           **?** |
|                          |            |                |             |             |                  |                  |                 |                 |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 100              | 101,386,159.9 ns |   155,064.61 ns |   232,093.42 ns |     ? |       ? |      - |  419582 B |           ? |

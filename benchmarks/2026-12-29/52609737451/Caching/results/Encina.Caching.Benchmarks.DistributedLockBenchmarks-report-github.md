```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.57 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                   | Job        | IterationCount | LaunchCount | concurrencyLevel | Mean             | Error            | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |----------------- |-----------------:|-----------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **?**                |         **389.8 ns** |          **3.82 ns** |       **2.53 ns** |  **1.00** |    **0.00** | **0.0043** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | ?                |         411.4 ns |          1.30 ns |       0.86 ns |  1.06 |    0.01 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | ?                |         105.6 ns |          0.40 ns |       0.26 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | ?                |         443.6 ns |          2.09 ns |       1.38 ns |  1.14 |    0.01 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | ?                |         489.9 ns |          1.16 ns |       0.69 ns |  1.26 |    0.01 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| AcquireAndReleaseLock    | ShortRun   | 3              | 1           | ?                |         390.6 ns |         19.55 ns |       1.07 ns |  1.00 |    0.00 | 0.0043 |     392 B |        1.00 |
| TryAcquireAsync_Success  | ShortRun   | 3              | 1           | ?                |         412.7 ns |          8.42 ns |       0.46 ns |  1.06 |    0.00 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | ShortRun   | 3              | 1           | ?                |         104.8 ns |          1.97 ns |       0.11 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | ShortRun   | 3              | 1           | ?                |         434.9 ns |          9.22 ns |       0.51 ns |  1.11 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | ShortRun   | 3              | 1           | ?                |         487.9 ns |        101.77 ns |       5.58 ns |  1.25 |    0.01 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **10**               |  **53,314,300.6 ns** |  **1,287,393.52 ns** | **851,531.11 ns** |     **?** |       **?** |      **-** |   **17842 B** |           **?** |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 10               |  52,375,763.3 ns | 15,225,237.75 ns | 834,546.66 ns |     ? |       ? |      - |   17842 B |           ? |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **50**               | **101,687,879.1 ns** |    **358,529.57 ns** | **213,355.20 ns** |     **?** |       **?** |      **-** |  **184147 B** |           **?** |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 50               | 101,413,680.9 ns |  6,458,206.64 ns | 353,996.10 ns |     ? |       ? |      - |  187973 B |           ? |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **100**              | **101,283,289.6 ns** |    **459,728.50 ns** | **304,081.94 ns** |     **?** |       **?** |      **-** |  **415518 B** |           **?** |
|                          |            |                |             |                  |                  |                  |               |       |         |        |           |             |
| ConcurrentLockContention | ShortRun   | 3              | 1           | 100              | 101,570,274.7 ns |  6,116,727.61 ns | 335,278.48 ns |     ? |       ? |      - |  409133 B |           ? |

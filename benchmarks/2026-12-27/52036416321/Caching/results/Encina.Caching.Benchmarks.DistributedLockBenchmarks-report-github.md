```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.97 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                   | Job        | IterationCount | LaunchCount | WarmupCount | concurrencyLevel | Mean             | Error         | StdDev        | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------- |----------- |--------------- |------------ |------------ |----------------- |-----------------:|--------------:|--------------:|------:|--------:|-------:|----------:|------------:|
| **AcquireAndReleaseLock**    | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **?**                |         **381.5 ns** |       **1.00 ns** |       **0.66 ns** |  **1.00** |    **0.00** | **0.0043** |     **392 B** |        **1.00** |
| TryAcquireAsync_Success  | Job-YFEFPZ | 10             | Default     | 3           | ?                |         407.1 ns |       2.22 ns |       1.47 ns |  1.07 |    0.00 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | Job-YFEFPZ | 10             | Default     | 3           | ?                |         103.7 ns |       0.26 ns |       0.14 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | Job-YFEFPZ | 10             | Default     | 3           | ?                |         436.2 ns |       0.97 ns |       0.64 ns |  1.14 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | Job-YFEFPZ | 10             | Default     | 3           | ?                |         487.8 ns |       0.66 ns |       0.43 ns |  1.28 |    0.00 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |             |                  |                  |               |               |       |         |        |           |             |
| AcquireAndReleaseLock    | MediumRun  | 15             | 2           | 10          | ?                |         384.3 ns |       0.58 ns |       0.83 ns |  1.00 |    0.00 | 0.0043 |     392 B |        1.00 |
| TryAcquireAsync_Success  | MediumRun  | 15             | 2           | 10          | ?                |         401.8 ns |       2.88 ns |       4.32 ns |  1.05 |    0.01 | 0.0043 |     392 B |        1.00 |
| IsLockedAsync_NotLocked  | MediumRun  | 15             | 2           | 10          | ?                |         102.1 ns |       0.33 ns |       0.49 ns |  0.27 |    0.00 | 0.0012 |     104 B |        0.27 |
| IsLockedAsync_Locked     | MediumRun  | 15             | 2           | 10          | ?                |         432.4 ns |       0.76 ns |       1.12 ns |  1.13 |    0.00 | 0.0048 |     400 B |        1.02 |
| ExtendLock               | MediumRun  | 15             | 2           | 10          | ?                |         489.2 ns |       4.64 ns |       6.95 ns |  1.27 |    0.02 | 0.0048 |     432 B |        1.10 |
|                          |            |                |             |             |                  |                  |               |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **10**               |  **49,915,449.6 ns** | **809,404.81 ns** | **535,371.17 ns** |     **?** |       **?** |      **-** |   **17842 B** |           **?** |
|                          |            |                |             |             |                  |                  |               |               |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 10               |  48,581,328.9 ns | 379,441.50 ns | 567,930.22 ns |     ? |       ? |      - |   17837 B |           ? |
|                          |            |                |             |             |                  |                  |               |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **50**               | **101,289,223.0 ns** | **286,604.43 ns** | **189,571.08 ns** |     **?** |       **?** |      **-** |  **190333 B** |           **?** |
|                          |            |                |             |             |                  |                  |               |               |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 50               | 101,554,318.5 ns | 324,230.62 ns | 485,293.16 ns |     ? |       ? |      - |  181549 B |           ? |
|                          |            |                |             |             |                  |                  |               |               |       |         |        |           |             |
| **ConcurrentLockContention** | **Job-YFEFPZ** | **10**             | **Default**     | **3**           | **100**              | **101,546,061.2 ns** | **437,293.21 ns** | **289,242.38 ns** |     **?** |       **?** |      **-** |  **398867 B** |           **?** |
|                          |            |                |             |             |                  |                  |               |               |       |         |        |           |             |
| ConcurrentLockContention | MediumRun  | 15             | 2           | 10          | 100              | 101,582,851.7 ns | 196,027.19 ns | 293,404.30 ns |     ? |       ? |      - |  395106 B |           ? |

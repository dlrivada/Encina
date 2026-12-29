```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 61,420.9 ns |   879.78 ns | 523.54 ns | 94.64 |    0.80 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    837.0 ns |     8.61 ns |   5.70 ns |  1.29 |    0.01 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    227.4 ns |     1.66 ns |   1.09 ns |  0.35 |    0.00 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  6,959.6 ns |    72.61 ns |  43.21 ns | 10.72 |    0.07 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    649.0 ns |     3.21 ns |   1.68 ns |  1.00 |    0.00 | 0.0362 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 62,405.6 ns | 6,991.09 ns | 383.21 ns | 95.73 |    0.53 | 3.4180 |   57600 B |       94.74 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    844.6 ns |    80.51 ns |   4.41 ns |  1.30 |    0.01 | 0.0420 |     704 B |        1.16 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    222.7 ns |     3.58 ns |   0.20 ns |  0.34 |    0.00 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  6,810.4 ns |   784.53 ns |  43.00 ns | 10.45 |    0.06 | 0.3510 |    5976 B |        9.83 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    651.9 ns |    19.48 ns |   1.07 ns |  1.00 |    0.00 | 0.0362 |     608 B |        1.00 |

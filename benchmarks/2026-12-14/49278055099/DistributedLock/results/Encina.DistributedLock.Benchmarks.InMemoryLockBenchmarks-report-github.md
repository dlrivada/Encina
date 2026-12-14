```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.66 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 62,180.0 ns |   507.03 ns | 301.73 ns |  96.86 |    1.36 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    825.7 ns |     7.69 ns |   5.08 ns |   1.29 |    0.02 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    238.1 ns |     2.10 ns |   1.39 ns |   0.37 |    0.01 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  6,773.0 ns |   166.65 ns | 110.23 ns |  10.55 |    0.22 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    642.1 ns |    13.51 ns |   8.93 ns |   1.00 |    0.00 | 0.0362 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |        |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 63,628.6 ns | 5,335.19 ns | 292.44 ns | 100.81 |    0.48 | 3.4180 |   57600 B |       94.74 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    838.8 ns |    88.81 ns |   4.87 ns |   1.33 |    0.01 | 0.0420 |     704 B |        1.16 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    227.1 ns |    48.67 ns |   2.67 ns |   0.36 |    0.00 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  6,711.1 ns |   805.70 ns |  44.16 ns |  10.63 |    0.07 | 0.3510 |    5976 B |        9.83 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    631.1 ns |    35.75 ns |   1.96 ns |   1.00 |    0.00 | 0.0362 |     608 B |        1.00 |

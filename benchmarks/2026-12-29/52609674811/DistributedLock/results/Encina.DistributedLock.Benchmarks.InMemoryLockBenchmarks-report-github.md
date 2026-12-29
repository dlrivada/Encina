```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 44,913.8 ns |   395.12 ns | 235.13 ns | 95.93 |    0.58 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    612.1 ns |     3.36 ns |   2.00 ns |  1.31 |    0.01 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    160.3 ns |     0.45 ns |   0.27 ns |  0.34 |    0.00 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  5,111.9 ns |    80.27 ns |  53.09 ns | 10.92 |    0.11 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    468.2 ns |     2.59 ns |   1.71 ns |  1.00 |    0.00 | 0.0367 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 45,021.8 ns | 4,378.39 ns | 239.99 ns | 96.07 |    0.69 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    664.1 ns |    47.18 ns |   2.59 ns |  1.42 |    0.01 | 0.0420 |     704 B |        1.14 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    161.2 ns |    18.36 ns |   1.01 ns |  0.34 |    0.00 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  5,738.2 ns | 1,270.06 ns |  69.62 ns | 12.24 |    0.15 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    468.7 ns |    54.07 ns |   2.96 ns |  1.00 |    0.00 | 0.0367 |     616 B |        1.00 |

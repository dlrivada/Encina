```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.34GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev      | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|------------:|-------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 37,536.8 ns |    593.95 ns |   353.45 ns |  99.33 |    1.01 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    518.2 ns |     18.93 ns |    12.52 ns |   1.37 |    0.03 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    127.0 ns |      5.94 ns |     3.93 ns |   0.34 |    0.01 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  4,180.5 ns |     68.45 ns |    40.73 ns |  11.06 |    0.12 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    377.9 ns |      3.21 ns |     1.91 ns |   1.00 |    0.00 | 0.0367 |     616 B |        1.00 |
|                                      |            |                |             |             |              |             |        |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 40,495.0 ns | 33,346.49 ns | 1,827.83 ns | 106.33 |    4.80 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    510.1 ns |     75.55 ns |     4.14 ns |   1.34 |    0.03 | 0.0420 |     704 B |        1.14 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    132.5 ns |     20.46 ns |     1.12 ns |   0.35 |    0.01 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  4,259.8 ns |    739.14 ns |    40.51 ns |  11.18 |    0.27 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    381.0 ns |    184.28 ns |    10.10 ns |   1.00 |    0.00 | 0.0367 |     616 B |        1.00 |

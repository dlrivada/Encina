```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.96GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.73 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev      | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|------------:|-------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 39,513.3 ns |  1,162.25 ns |   768.76 ns |  94.96 |    2.57 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    551.5 ns |     25.60 ns |    15.24 ns |   1.33 |    0.04 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    131.1 ns |      5.33 ns |     3.53 ns |   0.31 |    0.01 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  4,624.4 ns |    170.14 ns |   101.25 ns |  11.11 |    0.32 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    416.3 ns |     12.91 ns |     8.54 ns |   1.00 |    0.00 | 0.0367 |     616 B |        1.00 |
|                                      |            |                |             |             |              |             |        |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 41,160.8 ns | 24,962.77 ns | 1,368.29 ns | 102.03 |    3.79 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    533.4 ns |     78.50 ns |     4.30 ns |   1.32 |    0.03 | 0.0420 |     704 B |        1.14 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    124.3 ns |     14.56 ns |     0.80 ns |   0.31 |    0.01 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  4,571.0 ns |    804.01 ns |    44.07 ns |  11.33 |    0.28 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    403.6 ns |    202.34 ns |    11.09 ns |   1.00 |    0.00 | 0.0367 |     616 B |        1.00 |

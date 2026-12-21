```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.24 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 37,943.2 ns | 1,129.60 ns | 747.16 ns | 94.06 |    3.37 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    529.5 ns |    16.06 ns |   8.40 ns |  1.31 |    0.04 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    130.5 ns |     5.56 ns |   3.31 ns |  0.32 |    0.01 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  4,338.6 ns |    53.15 ns |  27.80 ns | 10.75 |    0.34 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    403.8 ns |    19.82 ns |  13.11 ns |  1.00 |    0.00 | 0.0367 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 37,549.8 ns | 8,622.60 ns | 472.63 ns | 91.46 |    3.46 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    519.6 ns |   178.45 ns |   9.78 ns |  1.27 |    0.05 | 0.0420 |     704 B |        1.14 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    133.4 ns |    34.76 ns |   1.91 ns |  0.32 |    0.01 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  4,638.4 ns | 5,401.93 ns | 296.10 ns | 11.30 |    0.75 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    411.0 ns |   321.28 ns |  17.61 ns |  1.00 |    0.00 | 0.0367 |     616 B |        1.00 |

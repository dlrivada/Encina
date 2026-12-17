```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.50GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 34,853.7 ns |   480.08 ns | 317.54 ns | 95.47 |    0.97 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    499.2 ns |    15.71 ns |   9.35 ns |  1.37 |    0.03 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    126.9 ns |    22.75 ns |  15.04 ns |  0.35 |    0.04 | 0.0143 |     240 B |        0.39 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  3,999.6 ns |    57.95 ns |  38.33 ns | 10.96 |    0.12 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    365.1 ns |     3.86 ns |   2.02 ns |  1.00 |    0.00 | 0.0367 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 35,141.2 ns | 1,587.12 ns |  87.00 ns | 91.18 |    4.61 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    475.7 ns |    44.28 ns |   2.43 ns |  1.23 |    0.06 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    122.1 ns |   186.61 ns |  10.23 ns |  0.32 |    0.03 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  3,991.2 ns |   839.36 ns |  46.01 ns | 10.36 |    0.53 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    386.3 ns |   425.16 ns |  23.30 ns |  1.00 |    0.00 | 0.0367 |     616 B |        1.00 |

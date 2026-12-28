```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.53GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev      | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|------------:|-------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 37,368.4 ns | 1,606.66 ns | 1,062.71 ns | 100.60 |    3.06 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    484.3 ns |    10.02 ns |     5.96 ns |   1.30 |    0.02 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    126.1 ns |    12.04 ns |     7.97 ns |   0.34 |    0.02 | 0.0143 |     240 B |        0.39 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  4,464.1 ns |   194.33 ns |   128.54 ns |  12.02 |    0.37 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    371.5 ns |     9.01 ns |     5.36 ns |   1.00 |    0.00 | 0.0367 |     616 B |        1.00 |
|                                      |            |                |             |             |             |             |        |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 37,076.0 ns | 4,597.58 ns |   252.01 ns |  96.06 |    2.92 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    475.6 ns |    55.86 ns |     3.06 ns |   1.23 |    0.04 | 0.0420 |     704 B |        1.14 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    117.6 ns |    97.32 ns |     5.33 ns |   0.30 |    0.02 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  4,272.8 ns |   826.09 ns |    45.28 ns |  11.07 |    0.35 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    386.3 ns |   239.29 ns |    13.12 ns |   1.00 |    0.00 | 0.0367 |     616 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.81 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 57,041.6 ns |   586.56 ns | 387.97 ns | 96.33 |    0.72 | 0.6714 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    781.0 ns |     4.21 ns |   2.50 ns |  1.32 |    0.01 | 0.0086 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    193.5 ns |     0.56 ns |   0.37 ns |  0.33 |    0.00 | 0.0026 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  6,317.2 ns |    42.10 ns |  25.05 ns | 10.67 |    0.06 | 0.0687 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    592.2 ns |     3.45 ns |   2.28 ns |  1.00 |    0.00 | 0.0067 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 57,068.2 ns | 4,925.54 ns | 269.99 ns | 97.39 |    0.42 | 0.6714 |   57600 B |       94.74 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    773.4 ns |    30.28 ns |   1.66 ns |  1.32 |    0.00 | 0.0076 |     704 B |        1.16 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    195.1 ns |    31.59 ns |   1.73 ns |  0.33 |    0.00 | 0.0026 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  6,355.2 ns | 1,118.10 ns |  61.29 ns | 10.85 |    0.09 | 0.0687 |    5976 B |        9.83 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    586.0 ns |    17.10 ns |   0.94 ns |  1.00 |    0.00 | 0.0067 |     608 B |        1.00 |

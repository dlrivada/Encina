```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 0.80GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.83 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 56,660.6 ns |   251.66 ns | 166.46 ns | 96.11 |    0.38 | 0.6714 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    779.5 ns |     5.31 ns |   2.78 ns |  1.32 |    0.01 | 0.0086 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    194.8 ns |     0.50 ns |   0.30 ns |  0.33 |    0.00 | 0.0026 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  6,413.4 ns |    36.69 ns |  24.27 ns | 10.88 |    0.05 | 0.0687 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    589.6 ns |     2.93 ns |   1.74 ns |  1.00 |    0.00 | 0.0067 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 57,264.5 ns | 5,656.85 ns | 310.07 ns | 96.93 |    0.49 | 0.6714 |   57600 B |       94.74 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    779.2 ns |    69.90 ns |   3.83 ns |  1.32 |    0.01 | 0.0076 |     704 B |        1.16 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    196.7 ns |    20.34 ns |   1.12 ns |  0.33 |    0.00 | 0.0026 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  6,419.3 ns | 2,134.22 ns | 116.98 ns | 10.87 |    0.17 | 0.0687 |    5976 B |        9.83 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    590.8 ns |    22.86 ns |   1.25 ns |  1.00 |    0.00 | 0.0067 |     608 B |        1.00 |

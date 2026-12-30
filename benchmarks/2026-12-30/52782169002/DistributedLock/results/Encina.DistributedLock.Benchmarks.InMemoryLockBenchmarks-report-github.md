```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.61 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 45,133.6 ns |   190.00 ns | 125.68 ns | 94.73 |    0.83 | 0.6714 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    621.5 ns |     3.93 ns |   2.60 ns |  1.30 |    0.01 | 0.0086 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    153.2 ns |     0.58 ns |   0.38 ns |  0.32 |    0.00 | 0.0026 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  5,116.1 ns |    12.35 ns |   8.17 ns | 10.74 |    0.09 | 0.0687 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    476.5 ns |     6.27 ns |   4.14 ns |  1.00 |    0.00 | 0.0072 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 45,257.0 ns | 4,328.58 ns | 237.26 ns | 95.91 |    0.45 | 0.6714 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    619.9 ns |    30.01 ns |   1.64 ns |  1.31 |    0.00 | 0.0076 |     704 B |        1.14 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    152.7 ns |     2.85 ns |   0.16 ns |  0.32 |    0.00 | 0.0026 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  5,089.6 ns |   176.97 ns |   9.70 ns | 10.79 |    0.02 | 0.0687 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    471.9 ns |    13.63 ns |   0.75 ns |  1.00 |    0.00 | 0.0072 |     616 B |        1.00 |

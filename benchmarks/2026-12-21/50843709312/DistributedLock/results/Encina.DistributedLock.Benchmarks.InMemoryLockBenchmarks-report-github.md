```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.13GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 45,060.0 ns |   222.33 ns | 132.31 ns | 97.43 |    0.83 | 0.6714 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    625.6 ns |     3.93 ns |   2.60 ns |  1.35 |    0.01 | 0.0086 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    150.3 ns |     0.92 ns |   0.61 ns |  0.32 |    0.00 | 0.0026 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  4,968.2 ns |    62.62 ns |  41.42 ns | 10.74 |    0.12 | 0.0687 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    462.5 ns |     5.94 ns |   3.93 ns |  1.00 |    0.00 | 0.0072 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 44,206.9 ns | 8,069.17 ns | 442.30 ns | 94.58 |    0.83 | 0.6714 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    613.1 ns |    19.10 ns |   1.05 ns |  1.31 |    0.00 | 0.0076 |     704 B |        1.14 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    148.7 ns |    54.07 ns |   2.96 ns |  0.32 |    0.01 | 0.0026 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  4,946.9 ns |   875.78 ns |  48.00 ns | 10.58 |    0.09 | 0.0687 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    467.4 ns |    15.70 ns |   0.86 ns |  1.00 |    0.00 | 0.0072 |     616 B |        1.00 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.03GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4


```
| Method                               | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error     | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------ |------------:|----------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 3           | 43,349.3 ns | 307.98 ns | 203.71 ns | 92.65 |    0.60 | 0.6714 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     | 3           |    602.0 ns |   5.28 ns |   3.49 ns |  1.29 |    0.01 | 0.0086 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     | 3           |    152.4 ns |   1.42 ns |   0.94 ns |  0.33 |    0.00 | 0.0026 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     | 3           |  5,047.6 ns |  18.06 ns |  11.95 ns | 10.79 |    0.06 | 0.0687 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     | 3           |    467.9 ns |   3.45 ns |   2.28 ns |  1.00 |    0.00 | 0.0072 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | MediumRun  | 15             | 2           | 10          | 44,288.7 ns | 317.55 ns | 475.29 ns | 96.05 |    1.38 | 0.6714 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | MediumRun  | 15             | 2           | 10          |    622.3 ns |   2.25 ns |   3.37 ns |  1.35 |    0.02 | 0.0086 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | MediumRun  | 15             | 2           | 10          |    153.6 ns |   0.71 ns |   1.04 ns |  0.33 |    0.00 | 0.0029 |     240 B |        0.39 |
| ParallelAcquire_10DifferentResources | MediumRun  | 15             | 2           | 10          |  5,080.8 ns |  10.41 ns |  15.25 ns | 11.02 |    0.11 | 0.0687 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | MediumRun  | 15             | 2           | 10          |    461.1 ns |   3.04 ns |   4.55 ns |  1.00 |    0.00 | 0.0072 |     616 B |        1.00 |

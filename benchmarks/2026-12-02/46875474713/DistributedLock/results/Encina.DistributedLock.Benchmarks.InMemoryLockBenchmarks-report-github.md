```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.59GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.02 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error        | StdDev    | Ratio | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|-------------:|----------:|------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 46,078.5 ns |    406.25 ns | 241.75 ns | 93.87 |    1.47 | 3.4180 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    639.0 ns |     14.73 ns |   8.76 ns |  1.30 |    0.03 | 0.0429 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    176.2 ns |      2.05 ns |   1.22 ns |  0.36 |    0.01 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  5,209.3 ns |     72.72 ns |  48.10 ns | 10.61 |    0.18 | 0.3510 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    491.0 ns |     11.61 ns |   7.68 ns |  1.00 |    0.00 | 0.0362 |     616 B |        1.00 |
|                                      |            |                |             |             |              |           |       |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 46,371.7 ns | 15,635.80 ns | 857.05 ns | 94.57 |    1.63 | 3.4180 |   57600 B |       94.74 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    651.4 ns |    102.65 ns |   5.63 ns |  1.33 |    0.01 | 0.0420 |     704 B |        1.16 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    179.1 ns |     16.21 ns |   0.89 ns |  0.37 |    0.00 | 0.0138 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  5,251.3 ns |    939.96 ns |  51.52 ns | 10.71 |    0.11 | 0.3510 |    5976 B |        9.83 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    490.4 ns |     64.58 ns |   3.54 ns |  1.00 |    0.00 | 0.0362 |     608 B |        1.00 |

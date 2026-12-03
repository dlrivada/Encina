```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon Platinum 8370C CPU 2.80GHz (Max: 2.79GHz), 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 12.05 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-YFEFPZ : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

WarmupCount=3  

```
| Method                               | Job        | IterationCount | LaunchCount | Mean        | Error       | StdDev    | Ratio  | RatioSD | Gen0   | Allocated | Alloc Ratio |
|------------------------------------- |----------- |--------------- |------------ |------------:|------------:|----------:|-------:|--------:|-------:|----------:|------------:|
| AcquireAndRelease_100Iterations      | Job-YFEFPZ | 10             | Default     | 66,388.5 ns |   400.76 ns | 238.49 ns | 100.92 |    1.07 | 2.1973 |   57600 B |       93.51 |
| IsLockedAsync_LockedResource         | Job-YFEFPZ | 10             | Default     |    880.0 ns |     2.60 ns |   1.55 ns |   1.34 |    0.01 | 0.0286 |     720 B |        1.17 |
| IsLockedAsync_UnlockedResource       | Job-YFEFPZ | 10             | Default     |    200.1 ns |     2.02 ns |   1.20 ns |   0.30 |    0.00 | 0.0091 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | Job-YFEFPZ | 10             | Default     |  7,055.7 ns |    63.38 ns |  41.92 ns |  10.73 |    0.12 | 0.2365 |    5976 B |        9.70 |
| TryAcquireAsync_SingleLock           | Job-YFEFPZ | 10             | Default     |    657.9 ns |    10.45 ns |   6.91 ns |   1.00 |    0.00 | 0.0238 |     616 B |        1.00 |
|                                      |            |                |             |             |             |           |        |         |        |           |             |
| AcquireAndRelease_100Iterations      | ShortRun   | 3              | 1           | 63,883.4 ns | 2,637.14 ns | 144.55 ns |  96.22 |    0.87 | 2.1973 |   57600 B |       94.74 |
| IsLockedAsync_LockedResource         | ShortRun   | 3              | 1           |    853.6 ns |    86.51 ns |   4.74 ns |   1.29 |    0.01 | 0.0277 |     704 B |        1.16 |
| IsLockedAsync_UnlockedResource       | ShortRun   | 3              | 1           |    202.3 ns |    24.06 ns |   1.32 ns |   0.30 |    0.00 | 0.0091 |     232 B |        0.38 |
| ParallelAcquire_10DifferentResources | ShortRun   | 3              | 1           |  7,050.0 ns |   169.86 ns |   9.31 ns |  10.62 |    0.09 | 0.2365 |    5976 B |        9.83 |
| TryAcquireAsync_SingleLock           | ShortRun   | 3              | 1           |    664.0 ns |   124.31 ns |   6.81 ns |   1.00 |    0.00 | 0.0238 |     608 B |        1.00 |

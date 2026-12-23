```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  2,071.2 ns |    391.28 ns |   305.49 ns |  1,973.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  2,150.1 ns |    788.70 ns |   615.77 ns |  1,978.0 ns |  1.06 |    0.32 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    119.6 ns |     58.25 ns |    51.64 ns |    100.0 ns |  0.06 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  1,904.5 ns |    441.20 ns |   368.42 ns |  1,953.0 ns |  0.94 |    0.21 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  4,756.3 ns |    413.34 ns |   345.16 ns |  4,657.0 ns |  2.34 |    0.35 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  7,918.3 ns | 81,673.94 ns | 4,476.82 ns |  9,965.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  7,724.7 ns | 77,549.43 ns | 4,250.75 ns |  9,564.0 ns |  1.42 |    1.31 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    317.0 ns |  4,851.15 ns |   265.91 ns |    300.0 ns |  0.06 |    0.07 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,416.0 ns | 74,181.57 ns | 4,066.14 ns |  9,955.0 ns |  1.54 |    1.36 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 11,069.7 ns | 75,140.05 ns | 4,118.68 ns | 12,629.0 ns |  2.03 |    1.66 |    5448 B |        7.02 |

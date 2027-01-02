```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  1,786.5 ns |     562.31 ns |   469.56 ns |  1,712.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  1,933.7 ns |     332.94 ns |   278.02 ns |  1,943.0 ns |  1.15 |    0.34 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    104.1 ns |      23.26 ns |    19.42 ns |    100.0 ns |  0.06 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  1,869.4 ns |     601.10 ns |   469.30 ns |  1,753.0 ns |  1.12 |    0.40 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  5,539.8 ns |   2,571.57 ns | 2,147.38 ns |  4,727.0 ns |  3.31 |    1.53 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  5,435.0 ns |  61,413.45 ns | 3,366.28 ns |  6,910.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  5,598.0 ns |  61,056.67 ns | 3,346.72 ns |  7,040.0 ns |  1.69 |    1.77 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    294.0 ns |   4,713.35 ns |   258.35 ns |    221.0 ns |  0.09 |    0.11 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  5,758.7 ns |  52,792.61 ns | 2,893.74 ns |  6,870.0 ns |  1.74 |    1.72 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 11,797.3 ns | 126,406.76 ns | 6,928.78 ns | 13,700.0 ns |  3.56 |    3.71 |    5448 B |        7.02 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.00GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.48 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  4,464.8 ns |    420.67 ns |   351.28 ns |  4,443.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  4,268.2 ns |    344.06 ns |   287.31 ns |  4,283.0 ns |  0.96 |    0.09 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    242.5 ns |     39.72 ns |    33.17 ns |    242.0 ns |  0.05 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,244.7 ns |    379.41 ns |   316.83 ns |  4,117.0 ns |  0.96 |    0.10 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  8,063.2 ns |    512.13 ns |   427.65 ns |  7,991.0 ns |  1.82 |    0.16 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  9,242.7 ns | 69,005.25 ns | 3,782.41 ns | 11,265.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 10,105.7 ns | 77,184.17 ns | 4,230.72 ns | 11,929.0 ns |  1.28 |    0.78 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    541.7 ns |  6,541.57 ns |   358.57 ns |    421.0 ns |  0.07 |    0.05 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  9,099.3 ns | 71,413.31 ns | 3,914.40 ns | 10,690.0 ns |  1.15 |    0.71 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 12,953.3 ns | 73,515.79 ns | 4,029.65 ns | 14,088.0 ns |  1.64 |    0.90 |    5448 B |        7.02 |

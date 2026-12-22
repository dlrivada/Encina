```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  4,310.5 ns |    423.22 ns |   353.40 ns | 4,406.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  4,510.0 ns |    487.25 ns |   406.88 ns | 4,437.0 ns |  1.05 |    0.13 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    179.5 ns |     17.10 ns |    13.35 ns |   180.0 ns |  0.04 |    0.00 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,209.5 ns |    370.54 ns |   309.41 ns | 4,237.0 ns |  0.98 |    0.11 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  7,889.6 ns |    456.62 ns |   381.30 ns | 7,992.0 ns |  1.84 |    0.17 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |            |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  6,963.7 ns | 65,010.01 ns | 3,563.42 ns | 5,869.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  7,007.3 ns | 59,628.53 ns | 3,268.44 ns | 6,160.0 ns |  1.18 |    0.69 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    410.3 ns |  3,425.27 ns |   187.75 ns |   470.0 ns |  0.07 |    0.04 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  7,858.3 ns | 54,018.25 ns | 2,960.92 ns | 6,189.0 ns |  1.33 |    0.70 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 11,073.3 ns | 60,634.80 ns | 3,323.60 ns | 9,765.0 ns |  1.87 |    0.90 |    5448 B |        7.02 |

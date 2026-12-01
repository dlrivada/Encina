```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.60GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  5,523.8 ns |    481.60 ns |   402.16 ns |  5,479.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  5,747.8 ns |    650.71 ns |   543.37 ns |  5,778.0 ns |  1.05 |    0.12 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    441.9 ns |     73.01 ns |    64.72 ns |    440.5 ns |  0.08 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  5,570.7 ns |    590.36 ns |   492.98 ns |  5,609.0 ns |  1.01 |    0.11 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  9,301.6 ns |    639.81 ns |   534.27 ns |  9,294.0 ns |  1.69 |    0.15 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,836.3 ns | 76,957.74 ns | 4,218.31 ns |  6,940.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,870.0 ns | 74,295.02 ns | 4,072.36 ns |  7,211.0 ns |  1.14 |    0.61 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    531.0 ns |  4,001.16 ns |   219.32 ns |    581.0 ns |  0.07 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,833.7 ns | 74,005.23 ns | 4,056.48 ns |  7,261.0 ns |  1.14 |    0.61 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 13,530.0 ns | 79,954.56 ns | 4,382.58 ns | 12,108.0 ns |  1.74 |    0.78 |    5448 B |        7.02 |

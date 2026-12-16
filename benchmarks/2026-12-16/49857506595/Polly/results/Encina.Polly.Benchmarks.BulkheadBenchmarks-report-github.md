```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.90GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.39 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  3,592.5 ns |   1,147.2 ns |    957.9 ns |  3,296.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  3,693.8 ns |   1,065.6 ns |    889.8 ns |  3,823.0 ns |  1.10 |    0.38 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    586.7 ns |     246.8 ns |    230.9 ns |    520.0 ns |  0.17 |    0.08 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,075.1 ns |     920.2 ns |    768.4 ns |  4,291.0 ns |  1.21 |    0.38 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  5,183.2 ns |     796.3 ns |    664.9 ns |  4,788.0 ns |  1.54 |    0.44 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  5,991.0 ns |  41,076.2 ns |  2,251.5 ns |  6,514.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 17,211.0 ns | 275,645.4 ns | 15,109.1 ns |  9,719.0 ns |  3.23 |    2.90 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    558.3 ns |   2,189.6 ns |    120.0 ns |    515.0 ns |  0.10 |    0.05 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,105.3 ns |  94,230.3 ns |  5,165.1 ns |  9,199.0 ns |  1.52 |    1.07 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 13,240.7 ns | 132,871.2 ns |  7,283.1 ns | 12,306.0 ns |  2.49 |    1.59 |    5448 B |        7.02 |

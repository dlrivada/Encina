```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.46 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,029.1 ns |     158.38 ns |   140.40 ns |  6,046.5 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  5,794.6 ns |     163.22 ns |   136.29 ns |  5,730.0 ns |  0.96 |    0.03 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    641.2 ns |      67.24 ns |    62.90 ns |    631.0 ns |  0.11 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,142.9 ns |     364.16 ns |   322.82 ns |  6,091.0 ns |  1.02 |    0.06 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 10,071.7 ns |     206.53 ns |   172.46 ns | 10,069.0 ns |  1.67 |    0.05 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,535.7 ns |  69,472.28 ns | 3,808.01 ns |  6,582.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,469.3 ns |  62,784.02 ns | 3,441.40 ns |  6,733.0 ns |  1.11 |    0.53 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    611.0 ns |     631.98 ns |    34.64 ns |    631.0 ns |  0.08 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,198.7 ns |  64,147.21 ns | 3,516.12 ns |  6,652.0 ns |  1.07 |    0.53 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 14,263.3 ns | 112,998.43 ns | 6,193.83 ns | 11,221.0 ns |  1.87 |    0.93 |    5448 B |        7.02 |

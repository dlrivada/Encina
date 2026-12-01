```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.06GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.88 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,169.3 ns |     186.64 ns |   155.85 ns |  6,182.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  6,375.8 ns |     137.02 ns |   114.42 ns |  6,432.0 ns |  1.03 |    0.03 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    510.9 ns |      68.45 ns |    57.16 ns |    510.0 ns |  0.08 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,087.5 ns |     108.84 ns |    90.89 ns |  6,121.0 ns |  0.99 |    0.03 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 10,042.8 ns |     174.27 ns |   136.06 ns | 10,063.0 ns |  1.63 |    0.05 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  9,080.7 ns |  67,489.19 ns | 3,699.31 ns |  7,444.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,826.3 ns |  75,314.43 ns | 4,128.24 ns |  6,802.0 ns |  1.07 |    0.55 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    567.7 ns |   2,490.34 ns |   136.50 ns |    631.0 ns |  0.07 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 10,332.0 ns | 113,856.84 ns | 6,240.88 ns |  7,373.0 ns |  1.25 |    0.77 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 12,823.7 ns |  68,726.17 ns | 3,767.11 ns | 11,311.0 ns |  1.55 |    0.61 |    5448 B |        7.02 |

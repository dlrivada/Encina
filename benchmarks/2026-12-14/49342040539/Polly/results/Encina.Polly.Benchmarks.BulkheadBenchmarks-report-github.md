```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.65 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,267.8 ns |    176.03 ns |   146.99 ns |  6,242.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  5,853.3 ns |    119.91 ns |   100.13 ns |  5,862.0 ns |  0.93 |    0.03 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    609.1 ns |     44.35 ns |    39.31 ns |    601.5 ns |  0.10 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  5,832.5 ns |    154.70 ns |   129.18 ns |  5,841.0 ns |  0.93 |    0.03 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  9,825.2 ns |    150.61 ns |   117.59 ns |  9,838.5 ns |  1.57 |    0.04 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,355.7 ns | 61,898.35 ns | 3,392.86 ns |  6,903.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,152.0 ns | 70,330.73 ns | 3,855.06 ns |  6,182.0 ns |  1.07 |    0.56 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    627.7 ns |  1,463.29 ns |    80.21 ns |    621.0 ns |  0.08 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  9,378.0 ns | 80,397.37 ns | 4,406.85 ns |  7,094.0 ns |  1.24 |    0.64 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 12,346.3 ns | 68,394.72 ns | 3,748.95 ns | 10,960.0 ns |  1.63 |    0.65 |    5448 B |        7.02 |

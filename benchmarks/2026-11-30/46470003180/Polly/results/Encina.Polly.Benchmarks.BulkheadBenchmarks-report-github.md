```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.24GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.8 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,595.5 ns |     104.83 ns |    87.54 ns |  6,602.0 ns |  1.00 |    0.00 |     784 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  6,624.6 ns |     238.67 ns |   211.57 ns |  6,557.5 ns |  1.00 |    0.03 |     784 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    538.1 ns |      30.24 ns |    26.81 ns |    541.0 ns |  0.08 |    0.00 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,719.7 ns |     347.22 ns |   307.81 ns |  6,573.0 ns |  1.02 |    0.05 |     672 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 10,511.3 ns |     169.57 ns |   132.39 ns | 10,495.0 ns |  1.59 |    0.03 |    5528 B |        7.05 |
|                                |            |                |             |             |             |               |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,870.7 ns |  70,298.64 ns | 3,853.31 ns |  6,813.0 ns |  1.00 |    0.00 |     784 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,997.0 ns |  61,641.02 ns | 3,378.75 ns |  7,344.0 ns |  1.13 |    0.51 |     784 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    625.0 ns |   2,433.13 ns |   133.37 ns |    702.0 ns |  0.08 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  9,705.0 ns |  95,344.24 ns | 5,226.14 ns |  7,003.0 ns |  1.22 |    0.69 |     672 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 14,637.7 ns | 113,784.57 ns | 6,236.92 ns | 11,492.0 ns |  1.84 |    0.90 |    5528 B |        7.05 |

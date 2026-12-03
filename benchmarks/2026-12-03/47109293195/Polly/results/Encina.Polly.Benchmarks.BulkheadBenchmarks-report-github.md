```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.21GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,112.8 ns |    206.25 ns |   172.23 ns |  6,131.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  6,135.4 ns |    189.09 ns |   157.90 ns |  6,101.0 ns |  1.00 |    0.04 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    425.0 ns |     61.17 ns |    47.76 ns |    420.5 ns |  0.07 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,620.8 ns |    873.54 ns |   774.37 ns |  6,241.0 ns |  1.08 |    0.13 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  9,863.7 ns |    493.20 ns |   411.84 ns |  9,788.0 ns |  1.61 |    0.08 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,763.0 ns | 66,334.36 ns | 3,636.01 ns |  7,093.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,609.3 ns | 70,276.95 ns | 3,852.12 ns |  6,873.0 ns |  1.08 |    0.54 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    594.3 ns |  4,243.94 ns |   232.62 ns |    480.0 ns |  0.07 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  9,130.3 ns | 69,811.63 ns | 3,826.61 ns |  7,544.0 ns |  1.15 |    0.55 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 13,064.3 ns | 65,460.71 ns | 3,588.12 ns | 11,181.0 ns |  1.65 |    0.64 |    5448 B |        7.02 |

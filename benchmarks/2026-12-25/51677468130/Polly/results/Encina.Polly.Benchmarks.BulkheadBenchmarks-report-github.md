```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6973P-C 3.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.58 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                         | Job        | LaunchCount | WarmupCount | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |------------ |------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | Default     | 5           | 4,750.0 ns | 420.38 ns | 351.03 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | Default     | 5           | 4,611.4 ns | 699.01 ns | 545.74 ns |  0.98 |    0.13 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | Default     | 5           |   285.9 ns |  66.74 ns |  59.16 ns |  0.06 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | Default     | 5           | 4,319.3 ns | 413.93 ns | 345.65 ns |  0.91 |    0.10 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | Default     | 5           | 6,842.1 ns | 541.99 ns | 423.15 ns |  1.45 |    0.14 |    5448 B |        7.02 |
|                                |            |             |             |            |           |           |       |         |           |             |
| TryAcquireAsync_HighLimit      | MediumRun  | 2           | 10          | 3,907.5 ns | 391.43 ns | 535.80 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | MediumRun  | 2           | 10          | 3,817.4 ns | 412.33 ns | 536.14 ns |  0.99 |    0.19 |     776 B |        1.00 |
| GetMetrics                     | MediumRun  | 2           | 10          |   249.0 ns |  39.57 ns |  52.82 ns |  0.06 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | MediumRun  | 2           | 10          | 3,815.3 ns | 291.23 ns | 398.64 ns |  0.99 |    0.17 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | MediumRun  | 2           | 10          | 7,179.4 ns | 511.62 ns | 682.99 ns |  1.87 |    0.30 |    5448 B |        7.02 |

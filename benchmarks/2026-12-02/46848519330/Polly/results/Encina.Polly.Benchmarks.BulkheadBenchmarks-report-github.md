```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.11GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.83 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  5,989.9 ns |    353.44 ns |   313.32 ns |  5,971.5 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  5,954.1 ns |    155.05 ns |   129.47 ns |  5,951.0 ns |  1.00 |    0.05 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    483.9 ns |     38.51 ns |    32.16 ns |    490.0 ns |  0.08 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,202.2 ns |    258.60 ns |   229.24 ns |  6,166.5 ns |  1.04 |    0.06 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 10,186.9 ns |    401.63 ns |   356.03 ns | 10,124.0 ns |  1.70 |    0.10 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,526.3 ns | 67,141.52 ns | 3,680.25 ns |  6,683.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  9,197.0 ns | 86,002.30 ns | 4,714.08 ns |  7,013.0 ns |  1.20 |    0.66 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    624.7 ns |  1,836.22 ns |   100.65 ns |    631.0 ns |  0.08 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,432.0 ns | 62,220.99 ns | 3,410.54 ns |  6,672.0 ns |  1.10 |    0.52 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 12,526.3 ns | 68,652.30 ns | 3,763.06 ns | 11,010.0 ns |  1.63 |    0.66 |    5448 B |        7.02 |

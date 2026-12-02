```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  4,046.8 ns |     383.11 ns |   319.91 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  4,285.4 ns |     359.86 ns |   280.95 ns |  1.07 |    0.11 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    243.8 ns |      27.46 ns |    21.44 ns |  0.06 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,535.0 ns |     300.34 ns |   250.80 ns |  1.13 |    0.11 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  7,240.9 ns |     422.00 ns |   352.39 ns |  1.80 |    0.17 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  7,881.7 ns |  59,283.36 ns | 3,249.52 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,929.7 ns |  65,243.08 ns | 3,576.19 ns |  1.27 |    0.65 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    357.3 ns |   2,799.70 ns |   153.46 ns |  0.05 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  7,734.7 ns |  60,885.16 ns | 3,337.32 ns |  1.10 |    0.59 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 11,871.0 ns | 106,859.88 ns | 5,857.35 ns |  1.69 |    0.98 |    5448 B |        7.02 |

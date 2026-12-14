```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.12GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.29 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  2,334.6 ns |     812.27 ns |   678.29 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  4,361.9 ns |     948.01 ns |   740.14 ns |  2.02 |    0.64 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    150.6 ns |      41.96 ns |    35.03 ns |  0.07 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  2,372.1 ns |     802.42 ns |   670.06 ns |  1.10 |    0.43 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  6,577.5 ns |   1,139.39 ns |   889.56 ns |  3.04 |    0.91 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           | 10,721.0 ns | 111,011.83 ns | 6,084.93 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,990.7 ns |  80,875.51 ns | 4,433.06 ns |  1.07 |    0.77 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    403.7 ns |   5,220.20 ns |   286.14 ns |  0.05 |    0.04 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  6,684.7 ns |  54,579.98 ns | 2,991.71 ns |  0.80 |    0.55 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 10,271.0 ns |  57,892.54 ns | 3,173.29 ns |  1.23 |    0.75 |    5448 B |        7.02 |

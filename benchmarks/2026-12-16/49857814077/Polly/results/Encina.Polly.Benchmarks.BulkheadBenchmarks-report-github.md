```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.20GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev       | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|-------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           | 14,231.4 ns |   6,213.05 ns |  5,507.70 ns | 17,233.5 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           | 10,536.1 ns |   6,441.38 ns |  6,025.27 ns |  7,279.0 ns |  0.94 |    0.83 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    347.3 ns |      30.80 ns |     27.31 ns |    349.5 ns |  0.03 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,215.2 ns |     218.02 ns |    170.22 ns |  4,225.0 ns |  0.37 |    0.23 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 15,555.5 ns |   3,826.46 ns |  3,392.06 ns | 14,004.0 ns |  1.38 |    0.91 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |              |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,681.3 ns |  58,817.21 ns |  3,223.97 ns |  9,809.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,957.7 ns |  70,397.68 ns |  3,858.73 ns | 10,318.0 ns |  1.16 |    0.65 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    577.7 ns |   7,258.74 ns |    397.88 ns |    403.0 ns |  0.08 |    0.06 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  9,325.7 ns |  65,101.76 ns |  3,568.45 ns | 10,920.0 ns |  1.21 |    0.64 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 19,226.7 ns | 232,032.41 ns | 12,718.48 ns | 15,497.0 ns |  2.50 |    1.82 |    5448 B |        7.02 |

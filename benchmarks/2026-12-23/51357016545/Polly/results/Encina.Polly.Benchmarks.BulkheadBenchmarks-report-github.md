```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.41GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.91 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           | 1,899.62 ns |    374.75 ns |   312.94 ns | 1,903.00 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           | 1,901.46 ns |    298.01 ns |   248.85 ns | 1,932.00 ns |  1.03 |    0.22 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    76.23 ns |     28.83 ns |    24.08 ns |    70.00 ns |  0.04 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           | 1,595.38 ns |    473.81 ns |   395.65 ns | 1,452.00 ns |  0.86 |    0.25 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 4,115.23 ns |    346.47 ns |   289.32 ns | 4,226.00 ns |  2.22 |    0.40 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           | 5,305.00 ns | 49,039.46 ns | 2,688.02 ns | 5,719.00 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 5,067.67 ns | 43,718.26 ns | 2,396.35 ns | 6,209.00 ns |  1.21 |    0.87 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |   317.00 ns |  4,772.29 ns |   261.59 ns |   230.00 ns |  0.08 |    0.07 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 5,098.00 ns | 48,443.26 ns | 2,655.34 ns | 5,939.00 ns |  1.21 |    0.91 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 7,491.33 ns | 47,615.19 ns | 2,609.95 ns | 8,112.00 ns |  1.78 |    1.15 |    5448 B |        7.02 |

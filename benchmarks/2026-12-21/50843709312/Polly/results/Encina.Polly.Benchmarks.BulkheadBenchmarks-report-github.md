```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.96 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           | 1,942.77 ns |    372.71 ns |   311.23 ns | 2,013.00 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           | 1,502.38 ns |    327.83 ns |   273.75 ns | 1,502.00 ns |  0.79 |    0.19 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    95.79 ns |     43.46 ns |    38.52 ns |    85.00 ns |  0.05 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           | 1,515.46 ns |    525.62 ns |   438.92 ns | 1,442.00 ns |  0.80 |    0.26 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 3,905.31 ns |    696.78 ns |   581.85 ns | 3,816.00 ns |  2.06 |    0.46 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           | 6,119.33 ns | 77,290.16 ns | 4,236.53 ns | 6,139.00 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 6,843.67 ns | 99,318.40 ns | 5,443.98 ns | 6,370.00 ns |  1.81 |    2.08 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |   317.00 ns |  4,276.86 ns |   234.43 ns |   241.00 ns |  0.08 |    0.09 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 5,462.00 ns | 52,586.64 ns | 2,882.45 ns | 6,100.00 ns |  1.44 |    1.38 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 7,778.33 ns | 48,742.56 ns | 2,671.74 ns | 8,443.00 ns |  2.06 |    1.76 |    5448 B |        7.02 |

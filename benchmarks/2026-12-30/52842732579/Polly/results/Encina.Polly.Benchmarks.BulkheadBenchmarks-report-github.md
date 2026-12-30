```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.69GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.01 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  4,578.6 ns |    461.08 ns |   359.98 ns | 4,572.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  4,671.3 ns |    833.20 ns |   738.61 ns | 4,507.0 ns |  1.03 |    0.18 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    217.9 ns |     82.68 ns |    69.05 ns |   200.0 ns |  0.05 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,449.6 ns |    446.05 ns |   372.47 ns | 4,497.0 ns |  0.98 |    0.11 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  8,037.5 ns |    718.26 ns |   599.78 ns | 7,982.0 ns |  1.77 |    0.18 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |            |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  7,013.7 ns | 70,614.18 ns | 3,870.60 ns | 5,528.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  7,715.0 ns | 54,997.36 ns | 3,014.59 ns | 7,742.0 ns |  1.32 |    0.71 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    404.0 ns |  2,974.17 ns |   163.02 ns |   371.0 ns |  0.07 |    0.04 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  7,277.7 ns | 68,226.65 ns | 3,739.73 ns | 6,129.0 ns |  1.24 |    0.77 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 10,846.7 ns | 61,158.56 ns | 3,352.31 ns | 9,655.0 ns |  1.85 |    0.91 |    5448 B |        7.02 |

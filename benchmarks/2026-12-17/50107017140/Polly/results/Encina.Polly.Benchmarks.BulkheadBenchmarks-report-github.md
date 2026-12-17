```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.14 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error       | StdDev     | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|------------:|-----------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,145.9 ns |    201.7 ns |   168.4 ns |  6,151.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  6,331.8 ns |    171.8 ns |   143.4 ns |  6,372.0 ns |  1.03 |    0.04 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    536.4 ns |    127.6 ns |   119.3 ns |    491.0 ns |  0.09 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,179.3 ns |    145.1 ns |   128.7 ns |  6,146.5 ns |  1.01 |    0.03 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 10,928.2 ns |    202.7 ns |   158.2 ns | 10,860.5 ns |  1.78 |    0.05 |    5448 B |        7.02 |
|                                |            |                |             |             |             |             |            |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,663.0 ns | 68,255.5 ns | 3,741.3 ns |  6,943.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,573.0 ns | 64,096.7 ns | 3,513.4 ns |  6,863.0 ns |  1.10 |    0.53 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    638.0 ns |  2,494.6 ns |   136.7 ns |    702.0 ns |  0.08 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,760.0 ns | 71,179.0 ns | 3,901.6 ns |  6,973.0 ns |  1.13 |    0.57 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 16,016.3 ns | 86,507.2 ns | 4,741.8 ns | 17,352.0 ns |  2.06 |    0.84 |    5448 B |        7.02 |

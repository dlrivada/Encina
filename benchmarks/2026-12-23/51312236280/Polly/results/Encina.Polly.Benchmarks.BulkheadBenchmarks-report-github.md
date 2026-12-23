```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.95GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           | 1,812.7 ns |    290.91 ns |   242.92 ns | 1,782.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           | 1,519.3 ns |    338.94 ns |   283.03 ns | 1,442.0 ns |  0.85 |    0.19 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |   119.3 ns |     37.96 ns |    31.69 ns |   110.0 ns |  0.07 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           | 1,563.8 ns |    345.93 ns |   288.87 ns | 1,632.0 ns |  0.88 |    0.19 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 4,792.7 ns |    249.29 ns |   208.17 ns | 4,838.0 ns |  2.69 |    0.37 |    5448 B |        7.02 |
|                                |            |                |             |             |            |              |             |            |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           | 5,451.7 ns | 60,432.95 ns | 3,312.53 ns | 6,971.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 5,301.3 ns | 51,358.73 ns | 2,815.15 ns | 6,300.0 ns |  1.55 |    1.53 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |   267.0 ns |  4,772.29 ns |   261.59 ns |   180.0 ns |  0.08 |    0.10 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 5,011.0 ns | 51,894.39 ns | 2,844.51 ns | 5,018.0 ns |  1.47 |    1.48 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 8,399.7 ns | 53,830.58 ns | 2,950.64 ns | 9,495.0 ns |  2.46 |    2.18 |    5448 B |        7.02 |

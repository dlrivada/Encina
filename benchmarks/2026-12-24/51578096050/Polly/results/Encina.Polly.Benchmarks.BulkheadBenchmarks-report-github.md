```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.57GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.99 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  4,399.9 ns |    218.93 ns |   182.81 ns |  4,397.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  4,473.2 ns |    418.78 ns |   326.95 ns |  4,556.5 ns |  1.02 |    0.08 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    228.8 ns |     34.22 ns |    26.71 ns |    230.0 ns |  0.05 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,248.8 ns |    310.47 ns |   259.26 ns |  4,176.0 ns |  0.97 |    0.07 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  7,917.9 ns |    545.02 ns |   455.12 ns |  7,902.0 ns |  1.80 |    0.12 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  7,354.7 ns | 70,067.73 ns | 3,840.65 ns |  5,959.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  7,184.0 ns | 68,801.06 ns | 3,771.22 ns |  6,069.0 ns |  1.15 |    0.71 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    504.0 ns |  1,818.62 ns |    99.68 ns |    511.0 ns |  0.08 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  6,990.3 ns | 59,319.75 ns | 3,251.52 ns |  5,448.0 ns |  1.12 |    0.64 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 11,387.3 ns | 72,026.20 ns | 3,948.00 ns | 11,116.0 ns |  1.82 |    0.91 |    5448 B |        7.02 |

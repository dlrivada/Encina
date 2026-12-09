```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,247.8 ns |    404.87 ns |   338.09 ns |  6,181.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  6,101.3 ns |    174.76 ns |   136.44 ns |  6,131.0 ns |  0.98 |    0.05 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    594.2 ns |     30.32 ns |    25.32 ns |    591.0 ns |  0.10 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  5,987.3 ns |    205.10 ns |   171.27 ns |  6,022.0 ns |  0.96 |    0.06 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  9,887.0 ns |    268.26 ns |   209.44 ns |  9,859.0 ns |  1.59 |    0.09 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,462.3 ns | 68,190.07 ns | 3,737.73 ns |  6,492.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,589.7 ns | 69,957.52 ns | 3,834.61 ns |  6,773.0 ns |  1.13 |    0.57 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    597.7 ns |  1,294.32 ns |    70.95 ns |    611.0 ns |  0.08 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,532.7 ns | 68,908.55 ns | 3,777.11 ns |  6,883.0 ns |  1.13 |    0.57 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 13,087.7 ns | 65,520.82 ns | 3,591.42 ns | 11,902.0 ns |  1.73 |    0.68 |    5448 B |        7.02 |

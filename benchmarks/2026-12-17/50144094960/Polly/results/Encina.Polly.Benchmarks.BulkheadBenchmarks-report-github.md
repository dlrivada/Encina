```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.98GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.9 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           | 14,672.7 ns |   7,196.99 ns | 6,732.07 ns | 17,010.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           | 16,454.3 ns |   4,808.10 ns | 4,262.25 ns | 18,294.0 ns |  1.47 |    0.96 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    295.3 ns |      53.51 ns |    44.68 ns |    286.0 ns |  0.03 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           | 14,781.9 ns |   7,253.53 ns | 6,784.96 ns | 17,755.0 ns |  1.32 |    1.03 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  9,397.7 ns |     397.86 ns |   332.23 ns |  9,351.0 ns |  0.84 |    0.49 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  9,472.3 ns |  65,848.84 ns | 3,609.40 ns | 11,098.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 10,559.3 ns |  85,001.70 ns | 4,659.23 ns | 11,008.0 ns |  1.27 |    0.75 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    566.7 ns |   6,501.97 ns |   356.39 ns |    372.0 ns |  0.07 |    0.05 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  9,260.0 ns |  65,855.15 ns | 3,609.74 ns | 10,919.0 ns |  1.11 |    0.62 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 22,482.3 ns | 127,514.96 ns | 6,989.53 ns | 22,831.0 ns |  2.71 |    1.38 |    5448 B |        7.02 |

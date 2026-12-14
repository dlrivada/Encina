```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 3.88GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.44 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           | 1,565.69 ns |     364.12 ns |   304.06 ns |  1,522.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           | 1,629.92 ns |     379.10 ns |   295.98 ns |  1,668.0 ns |  1.08 |    0.27 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    99.25 ns |      27.02 ns |    21.09 ns |    100.5 ns |  0.07 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           | 1,752.62 ns |     487.35 ns |   406.96 ns |  1,742.0 ns |  1.16 |    0.33 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 3,865.77 ns |     308.67 ns |   257.75 ns |  3,856.0 ns |  2.55 |    0.48 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           | 7,351.00 ns |  73,310.48 ns | 4,018.39 ns |  9,524.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 8,610.00 ns | 122,320.87 ns | 6,704.82 ns |  7,822.0 ns |  1.65 |    1.75 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |   377.33 ns |   6,596.82 ns |   361.59 ns |    301.0 ns |  0.07 |    0.09 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 6,269.33 ns |  67,762.55 ns | 3,714.29 ns |  8,022.0 ns |  1.20 |    1.11 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 8,599.67 ns |  64,909.05 ns | 3,557.88 ns | 10,336.0 ns |  1.65 |    1.34 |    5448 B |        7.02 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.23GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,169.0 ns |    185.12 ns |   144.53 ns |  6,206.5 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  6,075.4 ns |    359.13 ns |   318.36 ns |  6,071.5 ns |  0.99 |    0.05 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    448.5 ns |     42.40 ns |    35.41 ns |    451.0 ns |  0.07 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,184.8 ns |    514.95 ns |   402.04 ns |  6,046.5 ns |  1.00 |    0.07 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 10,142.6 ns |    209.66 ns |   175.08 ns | 10,159.0 ns |  1.64 |    0.05 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  8,986.7 ns | 63,057.39 ns | 3,456.39 ns |  7,143.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,529.0 ns | 62,314.48 ns | 3,415.67 ns |  6,902.0 ns |  1.03 |    0.47 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    661.3 ns |  2,337.07 ns |   128.10 ns |    691.0 ns |  0.08 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,582.3 ns | 64,412.92 ns | 3,530.69 ns |  6,742.0 ns |  1.04 |    0.48 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 12,539.7 ns | 64,176.41 ns | 3,517.73 ns | 11,251.0 ns |  1.52 |    0.56 |    5448 B |        7.02 |

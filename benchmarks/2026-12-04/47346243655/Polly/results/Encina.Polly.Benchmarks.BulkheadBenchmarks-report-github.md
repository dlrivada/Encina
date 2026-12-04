```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.48 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  3,830.7 ns |   1,241.6 ns |  1,036.8 ns | 3,736.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  3,479.5 ns |   1,010.0 ns |    843.4 ns | 3,529.0 ns |  1.00 |    0.46 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    513.2 ns |     155.8 ns |    138.1 ns |   497.5 ns |  0.15 |    0.07 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  2,282.3 ns |   1,078.5 ns |    842.0 ns | 1,727.0 ns |  0.65 |    0.35 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  5,134.0 ns |     916.4 ns |    715.4 ns | 4,739.0 ns |  1.47 |    0.60 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |            |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           | 14,409.3 ns | 290,124.5 ns | 15,902.7 ns | 8,931.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  6,351.0 ns |  42,407.0 ns |  2,324.5 ns | 7,165.0 ns |  1.38 |    1.53 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    363.7 ns |   2,378.4 ns |    130.4 ns |   375.0 ns |  0.08 |    0.09 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,339.7 ns |  91,433.4 ns |  5,011.8 ns | 7,684.0 ns |  1.81 |    2.26 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           |  9,350.3 ns |  49,139.6 ns |  2,693.5 ns | 9,509.0 ns |  2.03 |    2.18 |    5448 B |        7.02 |

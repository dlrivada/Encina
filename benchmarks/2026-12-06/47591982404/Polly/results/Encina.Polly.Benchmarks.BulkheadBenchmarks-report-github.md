```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 2.97GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.82 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                         | Job        | LaunchCount | WarmupCount | Mean        | Error       | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |------------ |------------ |------------:|------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | Default     | 5           | 10,402.7 ns | 6,747.58 ns | 6,311.69 ns |  9,537.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | Default     | 5           | 12,111.8 ns | 4,830.38 ns | 4,282.00 ns | 12,085.0 ns |  1.55 |    0.93 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | Default     | 5           |    389.0 ns |    63.41 ns |    56.21 ns |    404.5 ns |  0.05 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | Default     | 5           |  4,244.5 ns |   197.51 ns |   154.20 ns |  4,232.5 ns |  0.54 |    0.26 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | Default     | 5           |  8,004.0 ns |   322.80 ns |   269.55 ns |  8,026.0 ns |  1.03 |    0.48 |    5448 B |        7.02 |
|                                |            |             |             |             |             |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | MediumRun  | 2           | 10          |  8,070.1 ns | 3,373.64 ns | 4,729.37 ns |  6,155.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | MediumRun  | 2           | 10          |  6,086.2 ns | 1,437.88 ns | 2,015.71 ns |  5,168.0 ns |  0.95 |    0.49 |     776 B |        1.00 |
| GetMetrics                     | MediumRun  | 2           | 10          |    279.3 ns |    40.97 ns |    54.69 ns |    287.0 ns |  0.04 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | MediumRun  | 2           | 10          | 11,118.6 ns | 3,864.09 ns | 5,783.59 ns | 10,562.5 ns |  1.73 |    1.15 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | MediumRun  | 2           | 10          |  8,140.5 ns |   394.68 ns |   540.25 ns |  8,118.0 ns |  1.27 |    0.49 |    5448 B |        7.02 |

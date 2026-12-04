```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 11.45 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev     | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|-----------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  2,429.5 ns |   1,158.3 ns |   967.2 ns |  1,918.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  3,810.1 ns |     674.9 ns |   563.6 ns |  3,855.0 ns |  1.81 |    0.71 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    951.7 ns |     444.3 ns |   415.6 ns |    961.0 ns |  0.45 |    0.26 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  2,385.8 ns |     951.1 ns |   794.2 ns |  1,840.0 ns |  1.14 |    0.57 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  4,956.0 ns |     739.0 ns |   617.1 ns |  4,542.0 ns |  2.36 |    0.91 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |            |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  7,406.0 ns |  85,586.5 ns | 4,691.3 ns | 10,099.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 12,015.7 ns | 174,260.8 ns | 9,551.8 ns | 10,390.0 ns |  2.81 |    3.48 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    750.0 ns |  13,450.6 ns |   737.3 ns |    499.0 ns |  0.18 |    0.24 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  7,029.3 ns |  80,672.7 ns | 4,421.9 ns |  6,603.0 ns |  1.64 |    1.83 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 15,353.3 ns |  64,670.7 ns | 3,544.8 ns | 15,140.0 ns |  3.59 |    3.24 |    5448 B |        7.02 |

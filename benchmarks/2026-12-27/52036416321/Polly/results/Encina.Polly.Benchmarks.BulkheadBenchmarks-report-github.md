```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.10GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.35 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                         | Job        | LaunchCount | WarmupCount | Mean       | Error       | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |------------ |------------ |-----------:|------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | Default     | 5           | 3,818.9 ns | 1,260.19 ns |   983.87 ns | 3,747.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | Default     | 5           | 4,325.2 ns |   929.68 ns |   725.83 ns | 4,452.0 ns |  1.22 |    0.43 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | Default     | 5           |   167.2 ns |    72.17 ns |    63.98 ns |   135.0 ns |  0.05 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | Default     | 5           | 5,406.7 ns | 3,078.92 ns | 2,729.38 ns | 4,323.0 ns |  1.53 |    0.91 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | Default     | 5           | 7,018.3 ns | 1,189.36 ns |   928.57 ns | 7,415.0 ns |  1.98 |    0.66 |    5448 B |        7.02 |
|                                |            |             |             |            |             |             |            |       |         |           |             |
| TryAcquireAsync_HighLimit      | MediumRun  | 2           | 10          | 2,569.2 ns |   609.01 ns |   833.63 ns | 2,227.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | MediumRun  | 2           | 10          | 3,377.4 ns |   869.30 ns | 1,189.91 ns | 3,471.5 ns |  1.44 |    0.67 |     776 B |        1.00 |
| GetMetrics                     | MediumRun  | 2           | 10          |   669.0 ns |   263.26 ns |   385.88 ns |   597.0 ns |  0.29 |    0.19 |         - |        0.00 |
| AcquireAndRelease_Cycle        | MediumRun  | 2           | 10          | 2,430.7 ns |   550.51 ns |   753.55 ns | 2,309.0 ns |  1.04 |    0.44 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | MediumRun  | 2           | 10          | 6,289.5 ns |   613.14 ns |   839.27 ns | 6,508.5 ns |  2.69 |    0.86 |    5448 B |        7.02 |

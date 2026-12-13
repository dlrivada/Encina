```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 2.86GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.4 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v3

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                         | Job        | LaunchCount | WarmupCount | Mean        | Error       | StdDev      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |------------ |------------ |------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | Default     | 5           |  5,508.2 ns |   257.62 ns |   201.13 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | Default     | 5           |  5,364.9 ns |   335.83 ns |   280.43 ns |  0.98 |    0.06 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | Default     | 5           |    371.3 ns |   104.38 ns |    87.16 ns |  0.07 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | Default     | 5           |  5,612.2 ns |   923.37 ns |   771.06 ns |  1.02 |    0.14 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | Default     | 5           |  9,178.9 ns |   428.22 ns |   357.58 ns |  1.67 |    0.09 |    5448 B |        7.02 |
|                                |            |             |             |             |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | MediumRun  | 2           | 10          |  5,518.8 ns |   509.48 ns |   714.22 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | MediumRun  | 2           | 10          |  5,315.2 ns |   308.48 ns |   432.45 ns |  0.98 |    0.13 |     776 B |        1.00 |
| GetMetrics                     | MediumRun  | 2           | 10          |    341.7 ns |    52.19 ns |    73.16 ns |  0.06 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | MediumRun  | 2           | 10          |  5,099.6 ns |   291.28 ns |   398.71 ns |  0.94 |    0.13 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | MediumRun  | 2           | 10          | 10,395.3 ns | 1,253.87 ns | 1,673.89 ns |  1.91 |    0.37 |    5448 B |        7.02 |

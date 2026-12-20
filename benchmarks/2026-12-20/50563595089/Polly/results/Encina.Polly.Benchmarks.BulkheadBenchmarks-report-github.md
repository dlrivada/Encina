```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
INTEL XEON PLATINUM 8573C 3.48GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.87 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                         | Job        | LaunchCount | WarmupCount | Mean        | Error       | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |------------ |------------ |------------:|------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | Default     | 5           |  3,995.5 ns |   422.12 ns |   352.49 ns |  4,087.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | Default     | 5           | 11,424.7 ns | 5,979.43 ns | 5,593.16 ns | 12,552.0 ns |  2.88 |    1.39 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | Default     | 5           |    261.8 ns |    32.54 ns |    27.17 ns |    260.0 ns |  0.07 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | Default     | 5           |  3,940.1 ns |   371.09 ns |   309.88 ns |  3,844.0 ns |  0.99 |    0.11 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | Default     | 5           |  7,384.5 ns |   424.15 ns |   354.19 ns |  7,247.0 ns |  1.86 |    0.18 |    5448 B |        7.02 |
|                                |            |             |             |             |             |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | MediumRun  | 2           | 10          | 12,522.1 ns | 3,617.62 ns | 5,414.68 ns | 16,006.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | MediumRun  | 2           | 10          |  9,469.8 ns | 3,245.32 ns | 4,857.44 ns |  9,198.5 ns |  1.02 |    0.89 |     776 B |        1.00 |
| GetMetrics                     | MediumRun  | 2           | 10          |    299.8 ns |    22.97 ns |    31.44 ns |    302.5 ns |  0.03 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | MediumRun  | 2           | 10          |  9,665.9 ns | 5,335.37 ns | 7,651.82 ns |  4,720.5 ns |  1.04 |    1.16 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | MediumRun  | 2           | 10          | 12,781.7 ns | 4,746.32 ns | 6,653.68 ns |  7,742.0 ns |  1.37 |    1.20 |    5448 B |        7.02 |

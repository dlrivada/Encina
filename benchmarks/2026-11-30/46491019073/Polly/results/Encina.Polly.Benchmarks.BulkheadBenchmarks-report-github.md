```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.86 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,602.2 ns |     181.39 ns |   160.80 ns |  6,607.0 ns |  1.00 |    0.00 |     784 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  6,657.1 ns |     178.37 ns |   148.95 ns |  6,663.0 ns |  1.01 |    0.03 |     784 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    577.1 ns |      77.18 ns |    72.19 ns |    551.0 ns |  0.09 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,304.6 ns |     238.78 ns |   211.67 ns |  6,271.5 ns |  0.96 |    0.04 |     672 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 10,399.4 ns |     376.79 ns |   294.17 ns | 10,354.5 ns |  1.58 |    0.06 |    5528 B |        7.05 |
|                                |            |                |             |             |             |               |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           | 15,434.7 ns |  94,228.84 ns | 5,165.00 ns | 15,438.0 ns |  1.00 |    0.00 |     784 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  9,480.7 ns |  84,462.31 ns | 4,629.66 ns |  7,213.0 ns |  0.67 |    0.36 |     784 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    647.7 ns |   1,950.74 ns |   106.93 ns |    671.0 ns |  0.05 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 10,703.3 ns |  85,279.25 ns | 4,674.44 ns |  9,257.0 ns |  0.75 |    0.38 |     672 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 14,927.7 ns | 111,124.69 ns | 6,091.12 ns | 11,441.0 ns |  1.05 |    0.50 |    5528 B |        7.05 |

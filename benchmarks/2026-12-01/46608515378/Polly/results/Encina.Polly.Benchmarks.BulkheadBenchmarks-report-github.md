```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.17GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.9 GB Available
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,641.6 ns |    178.06 ns |   148.68 ns |  6,652.0 ns |  1.00 |    0.00 |     784 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  6,477.1 ns |    157.18 ns |   139.34 ns |  6,472.5 ns |  0.98 |    0.03 |     784 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    505.2 ns |     16.66 ns |    14.77 ns |    506.0 ns |  0.08 |    0.00 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,619.0 ns |    141.20 ns |   110.24 ns |  6,628.0 ns |  1.00 |    0.03 |     672 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 10,453.4 ns |    210.83 ns |   176.05 ns | 10,450.0 ns |  1.57 |    0.04 |    5528 B |        7.05 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  9,995.0 ns | 91,408.45 ns | 5,010.41 ns |  7,424.0 ns |  1.00 |    0.00 |     784 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  9,010.0 ns | 65,034.27 ns | 3,564.75 ns |  7,544.0 ns |  1.04 |    0.51 |     784 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    761.3 ns |  2,039.74 ns |   111.80 ns |    781.0 ns |  0.09 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,870.0 ns | 67,465.22 ns | 3,698.00 ns |  7,053.0 ns |  1.02 |    0.52 |     672 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 13,254.7 ns | 66,279.58 ns | 3,633.01 ns | 11,892.0 ns |  1.53 |    0.64 |    5528 B |        7.05 |

```

BenchmarkDotNet v0.15.8, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.64GHz, 1 CPU, 4 logical and 2 physical cores
.NET SDK 10.0.404
  [Host]     : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
  MediumRun  : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                         | Job        | LaunchCount | WarmupCount | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |------------ |------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | Default     | 5           | 5,609.3 ns | 354.41 ns | 314.18 ns |  1.00 |    0.08 |     784 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | Default     | 5           | 5,365.7 ns | 210.86 ns | 176.08 ns |  0.96 |    0.06 |     784 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | Default     | 5           |   430.9 ns |  70.82 ns |  62.78 ns |  0.08 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | Default     | 5           | 5,439.7 ns | 396.74 ns | 371.11 ns |  0.97 |    0.08 |     672 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | Default     | 5           | 8,409.9 ns | 278.20 ns | 246.62 ns |  1.50 |    0.09 |    5528 B |        7.05 |
|                                |            |             |             |            |           |           |       |         |           |             |
| TryAcquireAsync_HighLimit      | MediumRun  | 2           | 10          | 5,362.1 ns | 158.78 ns | 227.71 ns |  1.00 |    0.06 |     784 B |        1.00 |
| TryAcquireAsync_SmallLimit     | MediumRun  | 2           | 10          | 5,565.7 ns | 287.22 ns | 411.92 ns |  1.04 |    0.09 |     784 B |        1.00 |
| GetMetrics                     | MediumRun  | 2           | 10          |   343.0 ns |  28.68 ns |  40.21 ns |  0.06 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | MediumRun  | 2           | 10          | 5,123.3 ns | 137.34 ns | 187.99 ns |  0.96 |    0.05 |     672 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | MediumRun  | 2           | 10          | 8,379.6 ns | 319.51 ns | 447.90 ns |  1.57 |    0.10 |    5528 B |        7.05 |

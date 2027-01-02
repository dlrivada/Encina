```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.54GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.02 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  4,677.8 ns |    507.95 ns |   424.16 ns |  4,597.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  4,496.0 ns |    440.86 ns |   344.20 ns |  4,507.0 ns |  0.97 |    0.10 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    298.6 ns |     36.65 ns |    30.60 ns |    300.0 ns |  0.06 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,686.9 ns |    512.10 ns |   427.63 ns |  4,677.0 ns |  1.01 |    0.12 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  8,449.7 ns |    441.19 ns |   368.42 ns |  8,533.0 ns |  1.82 |    0.16 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  7,665.0 ns | 63,222.57 ns | 3,465.44 ns |  7,181.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  7,768.3 ns | 71,831.03 ns | 3,937.30 ns |  6,440.0 ns |  1.17 |    0.72 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    427.0 ns |  2,959.03 ns |   162.19 ns |    400.0 ns |  0.06 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  7,337.7 ns | 75,909.19 ns | 4,160.84 ns |  5,448.0 ns |  1.10 |    0.72 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 11,210.0 ns | 65,637.35 ns | 3,597.80 ns | 10,275.0 ns |  1.69 |    0.83 |    5448 B |        7.02 |

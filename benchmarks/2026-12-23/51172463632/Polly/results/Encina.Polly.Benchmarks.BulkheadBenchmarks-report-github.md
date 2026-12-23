```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.61GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  4,505.9 ns |     366.46 ns |   306.01 ns |  4,567.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  4,550.0 ns |     393.79 ns |   328.84 ns |  4,697.0 ns |  1.01 |    0.10 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    333.1 ns |      63.29 ns |    59.20 ns |    310.0 ns |  0.07 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,368.0 ns |     440.89 ns |   368.16 ns |  4,366.0 ns |  0.97 |    0.10 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 10,447.1 ns |   2,680.51 ns | 2,507.35 ns | 10,485.0 ns |  2.33 |    0.57 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  7,584.3 ns |  61,376.14 ns | 3,364.23 ns |  6,960.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 10,362.0 ns | 148,219.60 ns | 8,124.42 ns |  6,800.0 ns |  1.56 |    1.26 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    464.0 ns |   1,330.29 ns |    72.92 ns |    501.0 ns |  0.07 |    0.03 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  7,231.0 ns |  58,576.16 ns | 3,210.76 ns |  6,330.0 ns |  1.09 |    0.60 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 11,774.3 ns |  66,194.80 ns | 3,628.36 ns | 11,608.0 ns |  1.77 |    0.83 |    5448 B |        7.02 |

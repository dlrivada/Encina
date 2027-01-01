```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 2.70GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.38 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  4,408.3 ns |   1,139.1 ns |    951.2 ns |  4,722.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  3,053.0 ns |   1,165.9 ns |    973.6 ns |  3,366.0 ns |  0.74 |    0.34 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    547.1 ns |     332.4 ns |    310.9 ns |    529.0 ns |  0.13 |    0.09 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  4,279.1 ns |     689.3 ns |    575.6 ns |  4,400.0 ns |  1.04 |    0.37 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  6,235.8 ns |     734.2 ns |    613.1 ns |  6,282.0 ns |  1.51 |    0.53 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  9,565.0 ns |  70,108.8 ns |  3,842.9 ns | 11,072.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 14,969.7 ns | 225,557.6 ns | 12,363.6 ns |  9,425.0 ns |  1.81 |    1.62 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    542.3 ns |   3,281.9 ns |    179.9 ns |    635.0 ns |  0.07 |    0.04 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  6,676.0 ns |  69,402.1 ns |  3,804.2 ns |  8,378.0 ns |  0.81 |    0.56 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 16,117.0 ns | 185,600.3 ns | 10,173.4 ns | 13,858.0 ns |  1.95 |    1.44 |    5448 B |        7.02 |

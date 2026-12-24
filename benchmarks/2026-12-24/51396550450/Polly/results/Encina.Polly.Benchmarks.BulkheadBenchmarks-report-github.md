```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V45 4.18GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.93 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           | 1,657.8 ns |    461.11 ns |   385.04 ns | 1,723.00 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           | 1,523.0 ns |    358.87 ns |   280.18 ns | 1,482.50 ns |  0.97 |    0.30 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |   107.9 ns |     74.55 ns |    66.09 ns |    80.00 ns |  0.07 |    0.05 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           | 2,104.0 ns |    249.46 ns |   208.31 ns | 2,093.00 ns |  1.34 |    0.36 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 4,388.0 ns |    619.42 ns |   517.25 ns | 4,307.00 ns |  2.80 |    0.78 |    5448 B |        7.02 |
|                                |            |                |             |             |            |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           | 5,368.3 ns | 49,270.67 ns | 2,700.69 ns | 6,580.00 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 5,224.3 ns | 62,543.30 ns | 3,428.21 ns | 5,578.00 ns |  1.27 |    1.13 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |   297.3 ns |  4,334.58 ns |   237.59 ns |   261.00 ns |  0.07 |    0.07 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 5,475.0 ns | 57,900.44 ns | 3,173.72 ns | 6,470.00 ns |  1.33 |    1.12 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 7,654.7 ns | 58,356.94 ns | 3,198.74 ns | 8,823.00 ns |  1.86 |    1.37 |    5448 B |        7.02 |

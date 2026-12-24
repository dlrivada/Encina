```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
Intel Xeon 6975P-C 3.25GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.33 GB Total, 10.73 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error        | StdDev      | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|-------------:|------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,097.3 ns |   2,043.6 ns |  1,911.6 ns |  6,313.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  4,083.2 ns |   1,081.9 ns |    903.5 ns |  4,627.0 ns |  0.73 |    0.26 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    494.9 ns |     389.2 ns |    364.1 ns |    444.0 ns |  0.09 |    0.07 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  2,469.8 ns |     721.4 ns |    602.4 ns |  2,206.0 ns |  0.44 |    0.16 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  7,183.8 ns |     751.2 ns |    586.5 ns |  7,329.0 ns |  1.28 |    0.37 |    5448 B |        7.02 |
|                                |            |                |             |             |             |              |             |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  7,624.3 ns |  62,459.7 ns |  3,423.6 ns |  8,295.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,603.7 ns |  52,352.8 ns |  2,869.6 ns |  9,414.0 ns |  1.35 |    0.77 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    314.7 ns |   3,319.4 ns |    181.9 ns |    266.0 ns |  0.05 |    0.04 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 18,964.7 ns | 251,304.4 ns | 13,774.8 ns | 22,952.0 ns |  2.97 |    2.50 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           |  9,864.3 ns |  46,554.6 ns |  2,551.8 ns | 10,971.0 ns |  1.54 |    0.83 |    5448 B |        7.02 |

```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 2.45GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.84 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean        | Error         | StdDev       | Median      | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |------------:|--------------:|-------------:|------------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           |  6,351.9 ns |     564.96 ns |    500.83 ns |  6,231.5 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           |  6,190.8 ns |     154.54 ns |    129.05 ns |  6,202.0 ns |  0.98 |    0.07 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |    437.0 ns |      55.24 ns |     46.13 ns |    430.0 ns |  0.07 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           |  6,207.8 ns |     177.29 ns |    148.05 ns |  6,241.0 ns |  0.98 |    0.07 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           |  9,930.7 ns |     235.89 ns |    196.98 ns |  9,949.0 ns |  1.57 |    0.12 |    5448 B |        7.02 |
|                                |            |                |             |             |             |               |              |             |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           |  9,026.7 ns |  68,223.70 ns |  3,739.57 ns |  7,885.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           |  8,322.7 ns |  69,235.28 ns |  3,795.02 ns |  6,403.0 ns |  1.03 |    0.54 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |    581.0 ns |   1,424.88 ns |     78.10 ns |    621.0 ns |  0.07 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           |  8,559.7 ns |  69,352.35 ns |  3,801.44 ns |  6,533.0 ns |  1.05 |    0.54 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 21,083.0 ns | 331,331.34 ns | 18,161.39 ns | 11,291.0 ns |  2.60 |    2.19 |    5448 B |        7.02 |

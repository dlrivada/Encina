```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.66GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.85 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                         | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------- |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| TryAcquireAsync_HighLimit      | Job-IAMMPO | 15             | Default     | 5           | 4,460.4 ns |    373.01 ns |   311.48 ns | 4,517.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | Job-IAMMPO | 15             | Default     | 5           | 4,324.8 ns |    262.57 ns |   219.26 ns | 4,337.0 ns |  0.97 |    0.08 |     776 B |        1.00 |
| GetMetrics                     | Job-IAMMPO | 15             | Default     | 5           |   268.1 ns |     58.17 ns |    51.57 ns |   280.0 ns |  0.06 |    0.01 |         - |        0.00 |
| AcquireAndRelease_Cycle        | Job-IAMMPO | 15             | Default     | 5           | 4,296.5 ns |    277.20 ns |   231.47 ns | 4,366.0 ns |  0.97 |    0.08 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | Job-IAMMPO | 15             | Default     | 5           | 7,481.0 ns |    262.47 ns |   219.17 ns | 7,511.0 ns |  1.69 |    0.13 |    5448 B |        7.02 |
|                                |            |                |             |             |            |              |             |            |       |         |           |             |
| TryAcquireAsync_HighLimit      | ShortRun   | 3              | 1           | 3           | 6,803.7 ns | 59,118.91 ns | 3,240.51 ns | 5,538.0 ns |  1.00 |    0.00 |     776 B |        1.00 |
| TryAcquireAsync_SmallLimit     | ShortRun   | 3              | 1           | 3           | 7,110.3 ns | 64,202.58 ns | 3,519.16 ns | 6,129.0 ns |  1.19 |    0.68 |     776 B |        1.00 |
| GetMetrics                     | ShortRun   | 3              | 1           | 3           |   286.7 ns |  1,898.87 ns |   104.08 ns |   320.0 ns |  0.05 |    0.02 |         - |        0.00 |
| AcquireAndRelease_Cycle        | ShortRun   | 3              | 1           | 3           | 6,750.0 ns | 66,258.90 ns | 3,631.87 ns | 5,388.0 ns |  1.13 |    0.68 |     664 B |        0.86 |
| AcquireMultiple_ThenReleaseAll | ShortRun   | 3              | 1           | 3           | 9,918.0 ns | 59,221.01 ns | 3,246.10 ns | 8,823.0 ns |  1.67 |    0.76 |    5448 B |        7.02 |

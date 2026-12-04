```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.22GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.95 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   435.5 ns |     24.84 ns |    20.74 ns |   441.0 ns |  0.15 |    0.01 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   419.7 ns |      8.50 ns |     6.64 ns |   420.0 ns |  0.15 |    0.01 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,481.1 ns |    173.65 ns |   145.00 ns | 3,447.0 ns |  1.22 |    0.11 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 3,295.4 ns |    154.62 ns |   129.12 ns | 3,296.0 ns |  1.16 |    0.10 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,967.0 ns |    179.33 ns |   158.97 ns | 2,905.5 ns |  1.04 |    0.10 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   437.6 ns |     24.85 ns |    19.40 ns |   436.0 ns |  0.15 |    0.01 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,866.1 ns |    262.53 ns |   232.72 ns | 2,845.5 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   607.7 ns |  2,199.36 ns |   120.55 ns |   621.0 ns |  0.14 |    0.07 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   574.7 ns |  1,836.22 ns |   100.65 ns |   581.0 ns |  0.13 |    0.06 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 6,077.7 ns | 69,111.21 ns | 3,788.22 ns | 4,188.0 ns |  1.41 |    1.03 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 5,957.7 ns | 67,684.61 ns | 3,710.02 ns | 3,947.0 ns |  1.38 |    1.01 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 5,149.3 ns | 66,854.85 ns | 3,664.54 ns | 3,336.0 ns |  1.19 |    0.95 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   584.3 ns |  2,116.93 ns |   116.04 ns |   581.0 ns |  0.14 |    0.06 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 5,560.3 ns | 67,841.74 ns | 3,718.63 ns | 3,837.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

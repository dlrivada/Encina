```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 9V74 3.68GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 10.94 GB Available
.NET SDK 11.0.101
  [Host]     : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  Job-IAMMPO : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
  ShortRun   : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4

InvocationCount=1  UnrollFactor=1  

```
| Method                              | Job        | IterationCount | LaunchCount | WarmupCount | Mean       | Error        | StdDev      | Median     | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |--------------- |------------ |------------ |-----------:|-------------:|------------:|-----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | 15             | Default     | 5           |   169.5 ns |     44.89 ns |    37.48 ns |   151.0 ns |  0.08 |    0.02 |         - |        0.00 |
| GetState                            | Job-IAMMPO | 15             | Default     | 5           |   251.2 ns |     23.16 ns |    19.34 ns |   251.0 ns |  0.13 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,298.2 ns |    294.68 ns |   246.07 ns | 2,293.0 ns |  1.15 |    0.17 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | 15             | Default     | 5           | 2,371.4 ns |    280.08 ns |   248.28 ns | 2,358.5 ns |  1.18 |    0.17 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | 15             | Default     | 5           | 2,096.0 ns |    235.69 ns |   208.93 ns | 2,073.0 ns |  1.05 |    0.15 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | 15             | Default     | 5           |   215.8 ns |     71.60 ns |    59.79 ns |   211.0 ns |  0.11 |    0.03 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | 15             | Default     | 5           | 2,022.9 ns |    253.37 ns |   211.57 ns | 2,113.0 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |                |             |             |            |              |             |            |       |         |           |             |
| RecordFailure                       | ShortRun   | 3              | 1           | 3           |   394.3 ns |  2,463.47 ns |   135.03 ns |   391.0 ns |  0.12 |    0.07 |         - |        0.00 |
| GetState                            | ShortRun   | 3              | 1           | 3           |   384.3 ns |  2,926.59 ns |   160.42 ns |   371.0 ns |  0.12 |    0.07 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | ShortRun   | 3              | 1           | 3           | 4,967.0 ns | 55,877.88 ns | 3,062.86 ns | 4,056.0 ns |  1.53 |    1.16 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | ShortRun   | 3              | 1           | 3           | 4,734.3 ns | 60,708.47 ns | 3,327.64 ns | 3,546.0 ns |  1.46 |    1.20 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | ShortRun   | 3              | 1           | 3           | 4,236.3 ns | 58,979.63 ns | 3,232.87 ns | 2,774.0 ns |  1.30 |    1.13 |     440 B |        1.00 |
| RecordSuccess                       | ShortRun   | 3              | 1           | 3           |   370.7 ns |  3,735.75 ns |   204.77 ns |   441.0 ns |  0.11 |    0.08 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | ShortRun   | 3              | 1           | 3           | 4,453.7 ns | 60,811.40 ns | 3,333.28 ns | 2,875.0 ns |  1.00 |    0.00 |     440 B |        1.00 |

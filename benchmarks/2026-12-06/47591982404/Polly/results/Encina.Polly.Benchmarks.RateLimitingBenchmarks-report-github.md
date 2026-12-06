```

BenchmarkDotNet v0.16.0-preview.2, Linux Ubuntu 26.04.1 LTS (Resolute Raccoon)
AMD EPYC 7763 3.08GHz, 1 CPU, 4 logical and 2 physical cores
Memory: 15.61 GB Total, 11.87 GB Available
.NET SDK 11.0.100
  [Host]     : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Job-IAMMPO : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  MediumRun  : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

InvocationCount=1  IterationCount=15  UnrollFactor=1  

```
| Method                              | Job        | LaunchCount | WarmupCount | Mean       | Error     | StdDev    | Ratio | RatioSD | Allocated | Alloc Ratio |
|------------------------------------ |----------- |------------ |------------ |-----------:|----------:|----------:|------:|--------:|----------:|------------:|
| RecordFailure                       | Job-IAMMPO | Default     | 5           |   453.1 ns |  24.89 ns |  19.43 ns |  0.14 |    0.01 |         - |        0.00 |
| GetState                            | Job-IAMMPO | Default     | 5           |   487.4 ns |  55.19 ns |  48.93 ns |  0.15 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | Job-IAMMPO | Default     | 5           | 3,376.3 ns |  78.62 ns |  65.65 ns |  1.06 |    0.08 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | Job-IAMMPO | Default     | 5           | 3,326.2 ns | 153.77 ns | 128.41 ns |  1.05 |    0.08 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | Job-IAMMPO | Default     | 5           | 3,203.7 ns |  70.37 ns |  58.76 ns |  1.01 |    0.07 |     440 B |        1.00 |
| RecordSuccess                       | Job-IAMMPO | Default     | 5           |   592.3 ns |  50.25 ns |  47.01 ns |  0.19 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | Job-IAMMPO | Default     | 5           | 3,193.9 ns | 269.62 ns | 239.01 ns |  1.00 |    0.00 |     440 B |        1.00 |
|                                     |            |             |             |            |           |           |       |         |           |             |
| RecordFailure                       | MediumRun  | 2           | 10          |   510.5 ns |  39.29 ns |  55.08 ns |  0.18 |    0.02 |         - |        0.00 |
| GetState                            | MediumRun  | 2           | 10          |   500.0 ns |  31.06 ns |  41.46 ns |  0.18 |    0.02 |         - |        0.00 |
| AcquireAndRecordSuccess_Combined    | MediumRun  | 2           | 10          | 3,352.0 ns |  70.66 ns |  96.73 ns |  1.20 |    0.08 |     336 B |        0.76 |
| AcquireAndRecordFailure_Combined    | MediumRun  | 2           | 10          | 3,333.6 ns | 113.06 ns | 158.50 ns |  1.19 |    0.09 |     336 B |        0.76 |
| AcquireAsync_WithAdaptiveThrottling | MediumRun  | 2           | 10          | 2,996.4 ns | 129.59 ns | 177.39 ns |  1.07 |    0.09 |     440 B |        1.00 |
| RecordSuccess                       | MediumRun  | 2           | 10          |   534.8 ns |  43.31 ns |  60.71 ns |  0.19 |    0.02 |         - |        0.00 |
| AcquireAsync_SimpleRateLimiting     | MediumRun  | 2           | 10          | 2,813.6 ns | 144.18 ns | 187.47 ns |  1.00 |    0.00 |     440 B |        1.00 |
